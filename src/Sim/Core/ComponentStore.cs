namespace Terra.Sim.Core;

/// <summary>All components of one type, in the order of the entity numbers.</summary>
internal abstract class ComponentStore
{
    private static int s_kinds;
    private static long s_marks;

    public long Revision { get; protected set; }

    public abstract string Name { get; }

    public abstract int Place { get; }

    public abstract int Count { get; protected set; }

    /// <summary>A store for a type that only its name gives, from a save. The numbers go up.</summary>
    public static ComponentStore Make(Type type, IReadOnlyList<int> ids, IReadOnlyList<object> components)
    {
        var store = (ComponentStore)Activator.CreateInstance(typeof(ComponentStore<>).MakeGenericType(type))!;
        for (var i = 0; i < ids.Count; i++)
        {
            store.Put(ids[i], components[i]);
        }
        return store;
    }

    /// <summary>A small number for each component type of this program. It is not part of any state.</summary>
    protected static int NewKind() => Interlocked.Increment(ref s_kinds) - 1;

    /// <summary>A number that no other store has. Two worlds in two threads can ask at the same time.</summary>
    protected static long NewMark() => Interlocked.Increment(ref s_marks);

    public abstract bool Remove(int id);

    protected abstract void Put(int id, object component);

    public abstract ComponentStore Copy();

    public abstract IEnumerable<(int Id, object Component)> Items();
}

/// <summary>
/// The components are in small leaves, and the number of the entity says where. So a question is only three steps. A copy
/// of the world shares the leaves, and a change copies one leaf and not the whole list.
/// </summary>
internal sealed class ComponentStore<T> : ComponentStore
    where T : class
{
    public static readonly int Kind = NewKind();

    private const int Bits = 6;
    private const int Size = 1 << Bits;
    private const int Mask = Size - 1;

    private Branch?[] _root = [];
    private (Entity, T)[]? _list;

    // Only a part with this mark belongs to this store alone. A copy gives a new mark to both stores.
    private long _mark = NewMark();
    private bool _ownsRoot = true;

    public override int Count { get; protected set; }

    public override int Place => Kind;

    public override string Name => typeof(T).FullName!;

    public T? Find(int id)
    {
        var at = id >> (2 * Bits);
        return (uint)at < (uint)_root.Length ? _root[at]?.Leaves[(id >> Bits) & Mask]?.Items[id & Mask] : null;
    }

    public void Set(int id, T component)
    {
        var leaf = OwnLeaf(id);
        ref var item = ref leaf.Items[id & Mask];
        if (item == null)
        {
            leaf.Count++;
            Count++;
        }
        item = component;
        Changed();
    }

    protected override void Put(int id, object component) => Set(id, (T)component);

    public override bool Remove(int id)
    {
        if (Find(id) == null)
        {
            return false;
        }
        var leaf = OwnLeaf(id);
        leaf.Items[id & Mask] = null;
        Count--;
        // The numbers of the entities only grow, so an empty part would stay for ever.
        if (--leaf.Count == 0)
        {
            ref var branch = ref _root[id >> (2 * Bits)];
            branch!.Leaves[(id >> Bits) & Mask] = null;
            branch = --branch.Count == 0 ? null : branch;
        }
        Changed();
        return true;
    }

    /// <summary>A list that never changes. The next read after a change makes a new one.</summary>
    public (Entity, T)[] List()
    {
        if (_list == null)
        {
            var list = new (Entity, T)[Count];
            var next = 0;
            foreach (var (first, leaf) in Leaves())
            {
                for (var i = 0; i < Size; i++)
                {
                    if (leaf.Items[i] is { } item)
                    {
                        list[next++] = (new(first + i), item);
                    }
                }
            }
            _list = list;
        }
        return _list;
    }

    public override ComponentStore Copy()
    {
        (_mark, _ownsRoot) = (NewMark(), false);
        return new ComponentStore<T>
        {
            _root = _root,
            _ownsRoot = false,
            _list = _list,
            Count = Count,
            Revision = Revision,
        };
    }

    public override IEnumerable<(int Id, object Component)> Items()
    {
        foreach (var (first, leaf) in Leaves())
        {
            for (var i = 0; i < Size; i++)
            {
                if (leaf.Items[i] is { } item)
                {
                    yield return (first + i, item);
                }
            }
        }
    }

    // In the order of the numbers.
    private IEnumerable<(int First, Leaf Leaf)> Leaves()
    {
        for (var at = 0; at < _root.Length; at++)
        {
            for (var i = 0; _root[at] is { } branch && i < Size; i++)
            {
                if (branch.Leaves[i] is { } leaf)
                {
                    yield return (((at << Bits) + i) << Bits, leaf);
                }
            }
        }
    }

    // The leaf of this number, for a change. It copies only the parts on the way to it that another world can see.
    private Leaf OwnLeaf(int id)
    {
        var at = id >> (2 * Bits);
        if (at >= _root.Length)
        {
            Array.Resize(ref _root, at + 1);
            _ownsRoot = true;
        }
        else if (!_ownsRoot)
        {
            (_root, _ownsRoot) = ([.. _root], true);
        }
        ref var branch = ref _root[at];
        if (branch?.Mark != _mark)
        {
            branch = new(_mark, branch);
        }
        ref var leaf = ref branch.Leaves[(id >> Bits) & Mask];
        if (leaf?.Mark != _mark)
        {
            branch.Count += leaf == null ? 1 : 0;
            leaf = new(_mark, leaf);
        }
        return leaf;
    }

    private void Changed()
    {
        Revision++;
        _list = null;
    }

    private sealed class Branch(long mark, Branch? before)
    {
        public long Mark { get; } = mark;

        public Leaf?[] Leaves { get; } = before == null ? new Leaf?[Size] : [.. before.Leaves];

        public int Count { get; set; } = before?.Count ?? 0;
    }

    private sealed class Leaf(long mark, Leaf? before)
    {
        public long Mark { get; } = mark;

        public T?[] Items { get; } = before == null ? new T?[Size] : [.. before.Items];

        public int Count { get; set; } = before?.Count ?? 0;
    }
}
