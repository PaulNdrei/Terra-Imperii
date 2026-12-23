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

    private readonly SortedDictionary<string, SortedDictionary<int, object>> _components = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, long> _revisions = new(StringComparer.Ordinal);
    private int _nextId = 1;

    public SimRandom Random { get; } = new(seed);

    public long Now { get; private set; }

    public Entity Create() => new(_nextId++);

    public void Destroy(Entity entity)
    {
        foreach (var (type, store) in _components)
        {
            if (store.Remove(entity.Id))
            {
                Changed(type);
            }
        }
    }

    public void Set<T>(Entity entity, T component)
        where T : class
    {
        if (!_components.TryGetValue(typeof(T).FullName!, out var store))
        {
            _components[typeof(T).FullName!] = store = [];
        }
        store[entity.Id] = component;
        Changed(typeof(T).FullName!);
    }

    /// <summary>
    /// Rises each time a component of the type is set or destroyed. A screen reads the list again only then.
    /// It is not part of the state, so it is not part of the hash.
    /// </summary>
    public long Revision<T>()
        where T : class => _revisions.GetValueOrDefault(typeof(T).FullName!);

    private void Changed(string type) => _revisions[type] = _revisions.GetValueOrDefault(type) + 1;

    public bool TryGet<T>(Entity entity, out T component)
        where T : class
    {
        component = null!;
        if (_components.TryGetValue(typeof(T).FullName!, out var store) && store.TryGetValue(entity.Id, out var found))
        {
            component = (T)found;
            return true;
        }
        return false;
    }

    public T Get<T>(Entity entity)
        where T : class =>
        TryGet<T>(entity, out var component)
            ? component
            : throw new KeyNotFoundException($"Entity {entity.Id} has no {typeof(T).Name}.");

    /// <summary>Every entity with the component, in number order. The caller can change the world while it reads.</summary>
    public IReadOnlyList<(Entity Entity, T Component)> All<T>()
        where T : class =>
        _components.TryGetValue(typeof(T).FullName!, out var store)
            ? [.. store.Select(item => (new Entity(item.Key), (T)item.Value))]
            : [];

    public void Tick()
    {
        foreach (var system in systems)
        {
            system.Tick(this);
        }
        Now++;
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
        foreach (var (type, store) in _components)
        {
            foreach (var (id, component) in store)
            {
                Add($"|{type}#{id}={component}");
            }
        }
        return hash;
    }
}
