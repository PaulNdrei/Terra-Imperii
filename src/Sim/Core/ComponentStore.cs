namespace Terra.Sim.Core;

/// <summary>What a world that shows only a part of another one does with a component.</summary>
public enum Taking : byte
{
    /// <summary>It is the same as in the whole world.</summary>
    Follow,

    /// <summary>It stays as it was, also when the whole world changes or loses it.</summary>
    Keep,

    /// <summary>It is not there.</summary>
    Leave,
}

/// <summary>All components of one type, in the order of the entity numbers.</summary>
internal abstract class ComponentStore
{
    /// <summary>A part has this many places, as a power of 2.</summary>
    protected const int Bits = 6;
    protected const int Size = 1 << Bits;
    protected const int Mask = Size - 1;

    // Both objects of a part: 8 bytes for each place, and what .NET adds.
    private const int PartBytes = (8 * Size) + 90;

    private static int s_kinds;

    public long Revision { get; protected set; }

    public abstract string Name { get; }

    public abstract int Place { get; }

    public abstract Type Type { get; }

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

    /// <summary>
    /// The memory of the store for one more entity, after the entity with the number before. A file from another person can
    /// put each entity alone in a part.
    /// </summary>
    public static long BytesFor(int before, int id) =>
        (before == 0 || before >> Bits != id >> Bits ? PartBytes : 0)
        + (before == 0 || before >> (2 * Bits) != id >> (2 * Bits) ? PartBytes : 0)
        + (((id >> (2 * Bits)) - (before >> (2 * Bits))) * 2 * 8);

    /// <summary>A small number for each component type of this program. It is not part of any state.</summary>
    protected static int NewKind() => Interlocked.Increment(ref s_kinds) - 1;

    public abstract bool Remove(int id);

    protected abstract void Put(int id, object component);

    public abstract ComponentStore Copy();

    public abstract IEnumerable<(int Id, object Component)> Items();

    /// <summary>An empty store of the same type.</summary>
    public abstract ComponentStore Empty();

    /// <summary>
    /// Takes over the components of another store, but only where the answer for the number is <see cref="Taking.Follow"/>.
    /// The revision rises only when something here is new. With the same answers as before, it asks only for what changed.
    /// </summary>
    public abstract void Follow(ComponentStore source, Func<int, Taking> taking, bool isSame);
}

/// <summary>
/// The components are in small leaves, and the number of the entity says where. So a question is only three steps. A copy
/// of the world shares the leaves, and a change copies one leaf and not the whole list.
/// </summary>
internal sealed class ComponentStore<T> : ComponentStore
    where T : class
{
    public static readonly int Kind = NewKind();

    private Branch?[] _root = [];
    private (Entity, T)[]? _list;

    // Only a part with this mark belongs to this store alone. A copy gives a new mark to both stores.
    private object _mark = new();
    private bool _ownsRoot = true;

    public override int Count { get; protected set; }

    public override int Place => Kind;

    public override string Name => typeof(T).FullName!;

    public override Type Type => typeof(T);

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
        (_mark, _ownsRoot) = (new(), false);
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

    public override ComponentStore Empty() => new ComponentStore<T>();

    public override void Follow(ComponentStore source, Func<int, Taking> taking, bool isSame)
    {
        var others = (ComponentStore<T>)source;
        foreach (var (entity, _) in List())
        {
            var isGone = others.Find(entity.Id) == null;
            if ((isGone || !isSame) && taking(entity.Id) is var way && (way == Taking.Leave || (isGone && way == Taking.Follow)))
            {
                Remove(entity.Id);
            }
        }
        foreach (var (entity, component) in others.List())
        {
            if (ReferenceEquals(Find(entity.Id), component))
            {
                continue;
            }
            // Also with the same answers as before, a new component can get another one, such as a new home.
            var way = taking(entity.Id);
            if (way == Taking.Follow)
            {
                Set(entity.Id, component);
            }
            else if (way == Taking.Leave)
            {
                Remove(entity.Id);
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
            Array.Resize(ref _root, Math.Max(at + 1, _root.Length * 2));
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

    private sealed class Branch(object mark, Branch? before)
    {
        public object Mark { get; } = mark;

        public Leaf?[] Leaves { get; } = before == null ? new Leaf?[Size] : [.. before.Leaves];

        public int Count { get; set; } = before?.Count ?? 0;
    }

    private sealed class Leaf(object mark, Leaf? before)
    {
        public object Mark { get; } = mark;

        public T?[] Items { get; } = before == null ? new T?[Size] : [.. before.Items];

        public int Count { get; set; } = before?.Count ?? 0;
    }
}
