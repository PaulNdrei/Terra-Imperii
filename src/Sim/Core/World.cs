using System.Text;

namespace Terra.Sim.Core;

/// <summary>The number of one thing in the world. The world never uses a number twice.</summary>
public readonly record struct Entity(int Id);

/// <summary>One rule of the game. It runs once in each tick, in the order of the world's list.</summary>
public interface ISystem
{
    void Tick(World world);
}

/// <summary>
/// The whole state of a game. An entity is a number, and its components say what it is and has.
/// The same seed and the same orders give the same world on each computer.
/// </summary>
public sealed class World(ulong seed, IReadOnlyList<ISystem> systems)
{
    public const int TicksPerSecond = 10;

    // The place of a store is the number of its type in this program. The hash does not depend on it.
    private ComponentStore?[] _stores = new ComponentStore?[32];
    private int _nextId = 1;

    public SimRandom Random { get; private set; } = new(seed);

    /// <summary>
    /// It is another one after each tick and after each order, also in a pause: an order is a new entity. So a save knows
    /// what is new without a look at the whole state.
    /// </summary>
    public (long Tick, int NextId) Moment => (Now, _nextId);

    public long Now { get; private set; }

    public Entity Create() => new(_nextId++);

    public void Destroy(Entity entity)
    {
        foreach (var store in _stores)
        {
            store?.Remove(entity.Id);
        }
    }

    public void Set<T>(Entity entity, T component)
        where T : class
    {
        var kind = ComponentStore<T>.Kind;
        if (kind >= _stores.Length)
        {
            Array.Resize(ref _stores, kind * 2);
        }
        ((ComponentStore<T>)(_stores[kind] ??= new ComponentStore<T>())).Set(entity.Id, component);
    }

    /// <summary>Takes one component away from an entity. It does nothing if the entity has none.</summary>
    public void Remove<T>(Entity entity)
        where T : class => Store<T>()?.Remove(entity.Id);

    /// <summary>
    /// Rises each time a component of the type is set or destroyed. A screen reads the list again only then.
    /// It is not part of the state, so it is not part of the hash.
    /// </summary>
    public long Revision<T>()
        where T : class => Store<T>()?.Revision ?? 0;

    public bool TryGet<T>(Entity entity, out T component)
        where T : class
    {
        component = Store<T>()?.Find(entity.Id)!;
        return component != null;
    }

    public bool Has<T>(Entity entity)
        where T : class => Store<T>()?.Find(entity.Id) != null;

    public T Get<T>(Entity entity)
        where T : class =>
        TryGet<T>(entity, out var component)
            ? component
            : throw new KeyNotFoundException($"Entity {entity.Id} has no {typeof(T).Name}.");

    /// <summary>Every entity with the component, in number order. The caller can change the world while it reads.</summary>
    public IReadOnlyList<(Entity Entity, T Component)> All<T>()
        where T : class => Store<T>()?.List() ?? [];

    public void Tick()
    {
        foreach (var system in systems)
        {
            system.Tick(this);
        }
        Now++;
    }

    /// <summary>
    /// The same state with other systems. A system can hold a cache, so two worlds never share a system.
    /// </summary>
    public World Copy(IReadOnlyList<ISystem> others) =>
        new(0, others)
        {
            Random = new(Random.State),
            Now = Now,
            _nextId = _nextId,
            _stores = [.. _stores.Select(store => store?.Copy())],
        };

    /// <summary>
    /// Takes over the state of a copy, which has no use after that. The screen keeps one world, and the rules run on
    /// another one in a thread. So a slow tick never stops the picture.
    /// </summary>
    public void Become(World copy) =>
        (_stores, _nextId, Now, Random) = (copy._stores, copy._nextId, copy.Now, copy.Random);

    /// <summary>
    /// Follows a whole world, but shows only a part of it. This world keeps its own components between two calls, so its
    /// revisions rise only for a change that somebody can see here.
    /// </summary>
    /// <param name="whole">The world of the rules.</param>
    /// <param name="last">The memory of the caller between two calls: the revisions of the whole world. It begins empty.</param>
    /// <param name="taking">What to do with the component of a type and an entity, or null when all of the type follows.</param>
    /// <param name="isSame">True when the answers are the same as in the last call. Then an unchanged list costs nothing.</param>
    public void Follow(World whole, Dictionary<int, long> last, Func<Type, Func<int, Taking>?> taking, bool isSame)
    {
        (Now, _nextId, Random) = (whole.Now, whole._nextId, new(whole.Random.State));
        if (_stores.Length < whole._stores.Length)
        {
            Array.Resize(ref _stores, whole._stores.Length);
        }
        for (var i = 0; i < whole._stores.Length; i++)
        {
            if (whole._stores[i] is { } source && !(isSame && last.TryGetValue(i, out var seen) && seen == source.Revision))
            {
                (_stores[i] ??= source.Empty()).Follow(source, taking(source.Type) ?? (_ => Taking.Follow), isSame);
                last[i] = source.Revision;
            }
        }
    }

    /// <summary>The components of each type, for a save.</summary>
    internal IEnumerable<ComponentStore> Stores => _stores.OfType<ComponentStore>();

    internal int NextId => _nextId;

    /// <summary>The world of a save.</summary>
    internal static World Restore(IReadOnlyList<ISystem> systems, long now, int nextId, ulong random, IReadOnlyList<ComponentStore> stores)
    {
        var world = new World(random, systems) { Now = now, _nextId = nextId };
        world._stores = new ComponentStore?[stores.Select(store => store.Place + 1).Append(world._stores.Length).Max()];
        foreach (var store in stores)
        {
            world._stores[store.Place] = store;
        }
        return world;
    }

    /// <summary>One number for the whole state (FNV-1a). Two computers compare it to find a difference.</summary>
    public ulong StateHash()
    {
        var hash = 0xCBF29CE484222325;
        void Add(string text)
        {
            foreach (var part in Encoding.UTF8.GetBytes(text))
            {
                hash = (hash ^ part) * 0x100000001B3;
            }
        }
        Add($"{Now}|{_nextId}|{Random.State}");
        foreach (var store in _stores.OfType<ComponentStore>().OrderBy(store => store.Name, StringComparer.Ordinal))
        {
            foreach (var (id, component) in store.Items())
            {
                Add($"|{store.Name}#{id}={component}");
            }
        }
        return hash;
    }

    private ComponentStore<T>? Store<T>()
        where T : class
    {
        var kind = ComponentStore<T>.Kind;
        return kind < _stores.Length ? (ComponentStore<T>?)_stores[kind] : null;
    }
}
