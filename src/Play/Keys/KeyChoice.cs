namespace Terra.Play.Keys;

/// <summary>What changes when an action gets a key.</summary>
/// <param name="Come">These get the new key: the action, and all that must go with it.</param>
/// <param name="Go">These had the new key, and get the old one.</param>
public sealed record KeySwap(IReadOnlyList<KeyAction> Come, IReadOnlyList<KeyAction> Go);

/// <summary>The keys that the player chose. No two actions that work at the same moment ever share one.</summary>
public sealed class KeyChoice
{
    private readonly IReadOnlyDictionary<KeyAction, string> _changed;

    private KeyChoice(IReadOnlyDictionary<KeyAction, string> changed) => _changed = changed;

    public static KeyChoice Default { get; } = new(new Dictionary<KeyAction, string>());

    public bool IsDefault => _changed.Count == 0;

    public string this[KeyAction action] => _changed.GetValueOrDefault(action, action.Key);

    /// <summary>What this key does at this moment, or null.</summary>
    public KeyAction? At(string key, KeyTime now) => KeyActions.All.FirstOrDefault(action => (action.At & now) != 0 && this[action] == key);

    /// <summary>
    /// Who must change when the action gets this key. An action that loses the key gets the old one. There it can meet
    /// others that had the old key too, and then these also change.
    /// </summary>
    public KeySwap Swap(KeyAction action, string key)
    {
        var old = this[action];
        List<KeyAction> come = [action];
        List<KeyAction> go = [];
        if (old == key)
        {
            return new(come, go);
        }
        bool Grow(List<KeyAction> these, string from, List<KeyAction> others)
        {
            KeyAction[] more = [.. KeyActions.All.Where(next => this[next] == from && !these.Contains(next) && others.Any(next.Meets))];
            these.AddRange(more);
            return more.Length > 0;
        }
        while (Grow(go, key, come) | Grow(come, old, go))
        {
        }
        return new(come, go);
    }

    /// <summary>The action gets this key, and the others swap when they must.</summary>
    public KeyChoice With(KeyAction action, string key)
    {
        var (old, swap) = (this[action], Swap(action, key));
        var all = KeyActions.All.ToDictionary(item => item, item => this[item]);
        foreach (var next in swap.Go)
        {
            all[next] = old;
        }
        foreach (var next in swap.Come)
        {
            all[next] = key;
        }
        return Of(all);
    }

    /// <summary>
    /// A key that is missing, broken or not free gives the default. When two keys collide, because somebody changed the file
    /// or a new version has a new action, the changed one goes back.
    /// </summary>
    public static KeyChoice Read(Func<string, string> value)
    {
        var all = KeyActions.All.ToDictionary(action => action, action => value(action.Name) is var key && KeyNames.IsFree(key) ? key : action.Key);

        // The defaults never collide, so in each round a changed key goes back, and this ends.
        while (KeyActions.All.FirstOrDefault(action => all[action] != action.Key && KeyActions.All.Any(other => action.Meets(other) && all[action] == all[other])) is { } bad)
        {
            all[bad] = bad.Key;
        }
        return Of(all);
    }

    /// <summary>An action with its first key has an empty value. So a better default of a new version reaches the player.</summary>
    public void Write(Action<string, string> set)
    {
        foreach (var action in KeyActions.All)
        {
            set(action.Name, _changed.GetValueOrDefault(action, ""));
        }
    }

    private static KeyChoice Of(Dictionary<KeyAction, string> all) =>
        new(all.Where(item => item.Value != item.Key.Key).ToDictionary(item => item.Key, item => item.Value));
}
