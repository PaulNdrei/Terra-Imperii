using Terra.Net.Messages;
using Terra.Net.Wire;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Saves;

namespace Terra.Net.Sharing;

/// <summary>
/// The computer with the city. It chooses the tick of each order and sends all orders of a tick to everybody. When a guest
/// leaves or breaks, only that guest is gone.
/// </summary>
public sealed class Host : Party
{
    /// <summary>The players of a city, with the host.</summary>
    public const int MostPlayers = MessageFormat.MostPlayers;

    /// <summary>The host waits when a guest is this many ticks behind.</summary>
    internal const int MostBehind = World.TicksPerSecond;

    internal const double SecondsForHello = 5;
    internal const double SecondsForCity = 180;
    internal const double SecondsStill = 60;
    private const int MostLines = 12;
    private const int MostRepairs = 3;
    private const int NearEnough = 5;
    private const int MostWaitingBytes = 256 << 10;
    private const int MostWaitingHashes = 20;

    private readonly IDoor _door;
    private readonly List<Peer> _peers = [];
    private readonly Queue<Given> _orders = [];
    private readonly Dictionary<long, byte[]> _written = [];
    private readonly Dictionary<long, Turn> _turns = [];
    private readonly Dictionary<int, int> _led = [];
    private readonly Snapshots _snapshots = new();
    private int[] _late = [];
    private int[] _toldLate = [];
    private long _next;
    private long _oldest;
    private int _ids;
    private long _pumped;

    public Host(IDoor door, string name, string version, TimeProvider? time = null)
        : base(version, time)
    {
        _door = door;
        Players = [new(0, PlayerNames.Clean(name))];
        _pumped = Time.GetTimestamp();
    }

    public override bool IsHost => true;

    private protected override IReadOnlyList<int> Late => _late;

    public override void Begin(World rules)
    {
        lock (Gate)
        {
            (_next, _oldest) = (rules.Now, rules.Now);
            for (var tick = _next; tick < _next + Delay; tick++)
            {
                Put(new(tick, []));
            }
        }
    }

    public override bool IsBehind(World rules) => false;

    public override void Ran(World rules)
    {
        Snapshot snapshot;
        lock (Gate)
        {
            if (rules.Now % TicksBetweenHashes != 0 || _peers.Count == 0)
            {
                return;
            }
            snapshot = _snapshots.Keep(rules, Leaders);
        }
        _ = Task.Run(() =>
        {
            var hash = snapshot.World.StateHash();
            lock (Gate)
            {
                snapshot.Hash = hash;
                foreach (var peer in _peers)
                {
                    Compare(peer, snapshot);
                }
            }
        });
    }

    private protected override void Pass(Order order) => Add(0, order);

    private protected override Turn? Next(World rules)
    {
        if (rules.Now != _next)
        {
            return null;
        }
        GiveCity(rules);
        _late = [.. _peers.Where(peer => peer.Stage == PeerStage.Playing && _next - peer.Reached >= MostBehind).Select(peer => peer.Id)];
        TellLate();
        if (_late.Length > 0)
        {
            return null;
        }
        Put(CloseTurn());
        var turn = _turns[_next++];
        Forget();
        foreach (var peer in _peers)
        {
            Feed(peer);
        }
        return turn;
    }

    private protected override void Work()
    {
        while (_door.Accept() is { } wire)
        {
            var line = new Line(wire, Time);
            if (_peers.Count >= MostLines)
            {
                line.Close(Reason.Full, Version);
                continue;
            }
            _peers.Add(new(line, Time.GetTimestamp()));
        }
        var seconds = Time.GetElapsedTime(_pumped).TotalSeconds;
        _pumped = Time.GetTimestamp();
        foreach (var peer in _peers.ToArray())
        {
            Listen(peer, seconds);
        }
    }

    private protected override void Leave()
    {
        foreach (var peer in _peers)
        {
            peer.Line.Close(Reason.Left, Version);
        }
        _peers.Clear();
        _door.Dispose();
    }

    private void Listen(Peer peer, double seconds)
    {
        try
        {
            while (peer.Line.Next() is { } message)
            {
                if (!peer.Allows(seconds))
                {
                    throw new DamagedException("Too many messages.");
                }
                seconds = 0;
                Hear(peer, message);
                if (!_peers.Contains(peer))
                {
                    return;
                }
            }
        }
        catch (DamagedException)
        {
            Remove(peer, Reason.Damaged);
            return;
        }
        if (!peer.Line.IsOpen)
        {
            Remove(peer, Reason.Left);
            return;
        }
        if (peer.Stage == PeerStage.Playing && _next - peer.Reached < MostBehind)
        {
            // It goes on, or it waits for another player as we do.
            peer.Since = Time.GetTimestamp();
        }
        var stage = Time.GetElapsedTime(peer.Since).TotalSeconds;
        var isLost = peer.Line.Silence > MostSilence;
        if (isLost || stage > peer.Stage switch { PeerStage.Greeting => SecondsForHello, PeerStage.Playing => SecondsStill, _ => SecondsForCity })
        {
            Remove(peer, isLost ? Reason.Lost : Reason.TooSlow);
            return;
        }
        Feed(peer);
        if (peer.Stage != PeerStage.Greeting)
        {
            peer.Line.KeepAlive();
        }
    }

    private void Hear(Peer peer, Message message)
    {
        switch (message)
        {
            case Closed:
                Remove(peer, Reason.Left);
                break;
            case Hello hello when peer.Stage == PeerStage.Greeting:
                Welcome(peer, hello);
                break;
            case Ping when peer.Stage != PeerStage.Greeting:
                break;
            case Wish wish when peer.Stage != PeerStage.Greeting:
                Add(peer.Id, wish.Order);
                break;
            case Reached reached when peer.Stage != PeerStage.Greeting:
                Follow(peer, reached);
                break;
            case HashOf hash when peer.Stage != PeerStage.Greeting:
                if (hash.City == peer.City && peer.Hashes.Count < MostWaitingHashes)
                {
                    peer.Hashes[hash.Tick] = hash.Value;
                    if (_snapshots.At(hash.Tick) is { } snapshot)
                    {
                        Compare(peer, snapshot);
                    }
                    else if (hash.Tick < _next)
                    {
                        // The copy is gone already.
                        peer.Hashes.Remove(hash.Tick);
                    }
                }
                break;
            default:
                throw new DamagedException($"A guest cannot say {message.GetType().Name} now.");
        }
    }

    private void Welcome(Peer peer, Hello hello)
    {
        if (hello.Format != MessageFormat.Version || hello.Version != Version)
        {
            Remove(peer, Reason.OtherVersion);
            return;
        }
        if (Players.Count >= MostPlayers)
        {
            Remove(peer, Reason.Full);
            return;
        }
        (peer.Id, peer.Name) = (++_ids, PlayerNames.Free(hello.Name, [.. Players.Select(player => player.Name)]));
        peer.Line.Send(new Welcome(peer.Id));
        Players = [.. Players, new(peer.Id, peer.Name)];
        TellPlayers();
        Tell(NewsKind.Joined, peer.Name);
        (peer.Stage, peer.Since) = (PeerStage.NeedsCity, Time.GetTimestamp());
    }

    private void Follow(Peer peer, Reached reached)
    {
        if (reached.City != peer.City || peer.Bytes is null)
        {
            return;
        }
        if (reached.Tick > peer.NextTurn || reached.Tick < peer.Reached)
        {
            throw new DamagedException("A guest ran a tick that it does not have.");
        }
        if (reached.Tick > peer.Reached)
        {
            peer.Reached = reached.Tick;
            if (peer.Stage == PeerStage.Playing)
            {
                peer.Since = Time.GetTimestamp();
            }
            else if (_next - peer.Reached <= NearEnough)
            {
                (peer.Stage, peer.Since) = (PeerStage.Playing, Time.GetTimestamp());
            }
        }
    }

    // The copy is from the moment between two ticks. So the guest needs exactly the turns from here on.
    private void GiveCity(World rules)
    {
        Snapshot? now = null;
        foreach (var peer in _peers.Where(peer => peer.Stage == PeerStage.NeedsCity))
        {
            Pack(peer, now ??= new(rules.Copy([]), Leaders), false);
        }
    }

    private void Pack(Peer peer, Snapshot snapshot, bool isAgain)
    {
        var city = ++peer.City;
        (peer.Stage, peer.Since, peer.Bytes, peer.BytesSent) = (PeerStage.Loading, Time.GetTimestamp(), null, 0);
        (peer.NextTurn, peer.Reached) = (snapshot.Tick, snapshot.Tick);
        peer.Hashes.Clear();
        _ = Task.Run(() =>
        {
            var bytes = CityFile.Write(snapshot.World, Version);
            lock (Gate)
            {
                if (peer.City == city && _peers.Contains(peer))
                {
                    peer.Bytes = bytes;
                    peer.Line.Send(new CityStart(city, snapshot.Tick, bytes.Length, isAgain, snapshot.Leaders));
                }
            }
        });
    }

    // The parts of the city wait for the wire, so a slow network never fills the memory.
    private void Feed(Peer peer)
    {
        if (peer.Bytes is not { } city)
        {
            return;
        }
        while (peer.BytesSent < city.Length && peer.Line.Waiting < MostWaitingBytes && peer.Line.IsOpen)
        {
            var size = Math.Min(MessageFormat.PartBytes, city.Length - peer.BytesSent);
            peer.Line.Send(new CityPart(city[peer.BytesSent..(peer.BytesSent + size)]));
            peer.BytesSent += size;
        }
        while (peer.BytesSent == city.Length && _written.TryGetValue(peer.NextTurn, out var turn) && peer.Line.Waiting < MostWaitingBytes && peer.Line.IsOpen)
        {
            peer.Line.SendWritten(turn);
            peer.NextTurn++;
        }
    }

    private void Compare(Peer peer, Snapshot snapshot)
    {
        if (snapshot.Hash is not { } right || !peer.Hashes.Remove(snapshot.Tick, out var other) || other == right || snapshot.Tick < _oldest)
        {
            return;
        }
        if (++peer.Repairs > MostRepairs)
        {
            Remove(peer, Reason.Different);
            return;
        }
        Pack(peer, snapshot, true);
    }

    // The first player who takes a body leads it. Nobody else can move it.
    private void Add(int player, Order order)
    {
        if (PersonOf(order) is { } person)
        {
            if (_led.TryGetValue(person, out var leader) && leader != player)
            {
                return;
            }
            if (order is TakeControl)
            {
                _led[person] = player;
            }
            else if (order is ReleaseControl)
            {
                _led.Remove(person);
            }
        }
        _orders.Enqueue(new(player, order));
    }

    private Turn CloseTurn()
    {
        List<Given> orders = [];
        var size = new ByteWriter();
        while (_orders.TryPeek(out var next) && orders.Count < MessageFormat.MostTurnOrders && size.Count < MessageFormat.MostTurnBytes - MessageFormat.MostOrderBytes)
        {
            OrderFormat.Write(size, next.Order);
            size.Number(next.Player);
            orders.Add(_orders.Dequeue());
        }
        return new(_next + Delay, orders);
    }

    private void Put(Turn turn) => (_turns[turn.Tick], _written[turn.Tick]) = (turn, MessageFormat.Write(turn));

    // A loading guest and the way back after a difference still need old turns.
    private void Forget()
    {
        var oldest = _peers.Where(peer => peer.City > 0).Select(peer => peer.NextTurn).Append(_snapshots.Oldest ?? _next).Append(_next).Min();
        for (; _oldest < oldest; _oldest++)
        {
            _turns.Remove(_oldest);
            _written.Remove(_oldest);
        }
    }

    private void TellLate()
    {
        var told = WaitingFor.Count > 0 ? _late : [];
        if (!told.SequenceEqual(_toldLate))
        {
            _toldLate = told;
            ToAll(new WaitFor(told));
        }
    }

    private void TellPlayers() => ToAll(new PlayerList(Players));

    private void ToAll(Message message)
    {
        foreach (var peer in _peers.Where(peer => peer.Id > 0))
        {
            peer.Line.Send(message);
        }
    }

    private void Remove(Peer peer, Reason reason)
    {
        if (!_peers.Remove(peer))
        {
            return;
        }
        peer.Line.Close(reason, Version);
        if (peer.Id == 0)
        {
            return;
        }
        Players = [.. Players.Where(player => player.Id != peer.Id)];
        Tell(reason == Reason.Left ? NewsKind.Left : NewsKind.Lost, peer.Name);
        TellPlayers();
        foreach (var person in _led.Where(item => item.Value == peer.Id).Select(item => item.Key).Order().ToArray())
        {
            // Nobody leads this body any more.
            Add(peer.Id, new ReleaseControl(person));
        }
        if (_peers.All(other => other.Id == 0))
        {
            _snapshots.Clear();
        }
    }
}

/// <summary>The city on its way to a guest is a normal save.</summary>
internal static class CityFile
{
    public static byte[] Write(World world, string version) =>
        SaveFile.Write(world, new SaveHeader { Version = version, City = 1, Speed = 1 }, []);
}
