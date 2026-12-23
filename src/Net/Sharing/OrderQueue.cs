using Terra.Net.Messages;
using Terra.Sim.Orders;

namespace Terra.Net.Sharing;

/// <summary>
/// The orders that wait for a turn. Each player has an own row, and the turn takes from one after another. So nobody can
/// block the others with very many orders.
/// </summary>
internal sealed class OrderQueue
{
    private const int MostOrders = 4_000;
    private const int MostBytes = 512 << 10;
    private readonly SortedDictionary<int, Row> _rows = [];

    // One player leads one person at most.
    private readonly Dictionary<int, int> _led = [];

    /// <summary>Adds an order. It is false when the row of the player is full.</summary>
    public bool Add(int player, Order order)
    {
        var size = new ByteWriter();
        OrderFormat.Write(size, order);
        if (!_rows.TryGetValue(player, out var row))
        {
            _rows[player] = row = new();
        }
        if (row.Orders.Count >= MostOrders || row.Bytes + size.Count > MostBytes)
        {
            return false;
        }
        row.Orders.Enqueue((order, size.Count));
        row.Bytes += size.Count;
        return true;
    }

    /// <summary>The body that the player leads is free again, and the orders for a body do not count any more.</summary>
    public void FreeBody(int player, bool isGone)
    {
        if (_rows.TryGetValue(player, out var row))
        {
            var rest = isGone ? [] : row.Orders.Where(item => Party.PersonOf(item.Order) is null).ToArray();
            (row.Orders, row.Bytes) = (new(rest), rest.Sum(item => item.Size));
        }
        if (_led.TryGetValue(player, out var person))
        {
            Add(player, new ReleaseControl(person));
        }
    }

    /// <summary>The orders of the next turn.</summary>
    public IReadOnlyList<Given> Take()
    {
        List<Given> orders = [];
        var bytes = 0;
        while (_rows.Count > 0)
        {
            foreach (var (player, row) in _rows.ToArray())
            {
                // A turn can get one more order than the player gave: the release of another body.
                if (orders.Count >= MessageFormat.MostTurnOrders - 1 || bytes > MessageFormat.MostTurnBytes)
                {
                    return orders;
                }
                if (!row.Orders.TryDequeue(out var next))
                {
                    _rows.Remove(player);
                    continue;
                }
                row.Bytes -= next.Size;
                bytes += next.Size + 10;
                Accept(orders, player, next.Order);
            }
        }
        return orders;
    }

    // The first player who takes a body leads it. Nobody else can move it.
    private void Accept(List<Given> orders, int player, Order order)
    {
        if (Party.PersonOf(order) is { } person)
        {
            if (_led.Any(item => item.Value == person && item.Key != player))
            {
                return;
            }
            if (order is TakeControl)
            {
                if (_led.TryGetValue(player, out var old) && old != person)
                {
                    orders.Add(new(player, new ReleaseControl(old)));
                }
                _led[player] = person;
            }
            else if (order is ReleaseControl && _led.TryGetValue(player, out var led) && led == person)
            {
                _led.Remove(player);
            }
        }
        orders.Add(new(player, order));
    }

    private sealed class Row
    {
        public Queue<(Order Order, int Size)> Orders { get; set; } = [];

        public int Bytes { get; set; }
    }
}
