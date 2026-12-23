namespace Terra.Sim.Core;

/// <summary>All components of one type, in the order of the entity numbers.</summary>
internal abstract class ComponentStore
{
    private static int s_kinds;

    public long Revision { get; protected set; }

    public abstract string Name { get; }

    /// <summary>A small number for each component type of this program. It is not part of any state.</summary>
    protected static int NewKind() => Interlocked.Increment(ref s_kinds) - 1;

    public abstract bool Remove(int id);

    public abstract ComponentStore Copy();

    public abstract IEnumerable<(int Id, object Component)> Items();
}

internal sealed class ComponentStore<T> : ComponentStore
    where T : class
{
    public static readonly int Kind = NewKind();

    // Two arrays with the same order. A new entity has the highest number, so most inserts go to the end.
    private int[] _ids = new int[8];
    private T[] _values = new T[8];
    private (Entity, T)[]? _list;

    // A copy uses the same arrays until one of the two worlds changes them. Most types do not change in a tick.
    private bool _sharesIds;
    private bool _sharesValues;

    public int Count { get; private set; }

    public override string Name => typeof(T).FullName!;

    public T? Find(int id)
    {
        var at = Array.BinarySearch(_ids, 0, Count, id);
        return at < 0 ? null : _values[at];
    }

    public void Set(int id, T component)
    {
        var at = Count > 0 && _ids[Count - 1] < id ? ~Count : Array.BinarySearch(_ids, 0, Count, id);
        OwnValues();
        if (at < 0)
        {
            OwnIds();
            Insert(~at, id);
            at = ~at;
        }
        _values[at] = component;
        Changed();
    }

    public override bool Remove(int id)
    {
        var at = Array.BinarySearch(_ids, 0, Count, id);
        if (at < 0)
        {
            return false;
        }
        OwnValues();
        OwnIds();
        Count--;
        Array.Copy(_ids, at + 1, _ids, at, Count - at);
        Array.Copy(_values, at + 1, _values, at, Count - at);
        _values[Count] = null!;
        Changed();
        return true;
    }

    /// <summary>A list that never changes. The next read after a change makes a new one.</summary>
    public (Entity, T)[] List()
    {
        if (_list == null)
        {
            _list = new (Entity, T)[Count];
            for (var i = 0; i < Count; i++)
            {
                _list[i] = (new(_ids[i]), _values[i]);
            }
        }
        return _list;
    }

    public override ComponentStore Copy()
    {
        _sharesIds = _sharesValues = true;
        return new ComponentStore<T>
        {
            _ids = _ids,
            _values = _values,
            _list = _list,
            _sharesIds = true,
            _sharesValues = true,
            Count = Count,
            Revision = Revision,
        };
    }

    public override IEnumerable<(int Id, object Component)> Items()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return (_ids[i], _values[i]);
        }
    }

    private void OwnIds()
    {
        if (_sharesIds)
        {
            (_ids, _sharesIds) = ([.. _ids], false);
        }
    }

    private void OwnValues()
    {
        if (_sharesValues)
        {
            (_values, _sharesValues) = ([.. _values], false);
        }
    }

    private void Changed()
    {
        Revision++;
        _list = null;
    }

    private void Insert(int at, int id)
    {
        if (Count == _ids.Length)
        {
            Array.Resize(ref _ids, Count * 2);
            Array.Resize(ref _values, Count * 2);
        }
        Array.Copy(_ids, at, _ids, at + 1, Count - at);
        Array.Copy(_values, at, _values, at + 1, Count - at);
        _ids[at] = id;
        Count++;
    }
}
