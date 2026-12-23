using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using Terra.Sim.Core;

namespace Terra.Sim.Saves;

/// <summary>A kind of thing in a save, with the names of its fields when the save was written.</summary>
internal sealed class SavedKind(string name)
{
    public string Name { get; set; } = name;

    /// <summary>The fields of a record, or the names of an enum.</summary>
    public List<string> Fields { get; } = [];

    public List<(Form Form, Form Inner)> Forms { get; } = [];
}

/// <summary>
/// One record of a save, before it becomes a record of the rules. A number is a long, a name of an enum is a text, and a
/// list is an array.
/// </summary>
internal sealed class SavedThing(SavedKind kind)
{
    public SavedKind Kind => kind;

    public List<object?> Values { get; } = [];

    public object? this[string field] => Values[kind.Fields.IndexOf(field)];
}

/// <summary>
/// A save that is open but not yet a world. The steps of <see cref="SaveSteps"/> change it, so they never need the code of
/// an old version.
/// </summary>
internal sealed class SavedWorld
{
    private const int LongestList = 50_000_000;
    private const int Deepest = 40;

    private readonly Stream _stream;
    private readonly List<SavedKind> _kinds = [];
    private readonly Dictionary<SavedKind, List<SavedThing>> _things = [];
    private readonly List<(List<int> Ids, List<SavedThing> Things)> _stores = [];
    private readonly long _now;
    private readonly int _nextId;
    private readonly ulong _random;

    private SavedWorld(Stream stream)
    {
        _stream = stream;
        (_now, _nextId, _random) = (Number(), (int)Number(), unchecked((ulong)Number()));
        for (var stores = Number(); stores > 0; stores--)
        {
            var (ids, things) = (new List<int>(), new List<SavedThing>());
            for (var count = Number(); count > 0; count--)
            {
                ids.Add((int)Number() + (ids.Count > 0 ? ids[^1] : 0));
                things.Add(Thing(0) ?? throw new InvalidDataException("A component is missing."));
            }
            _stores.Add((ids, things));
        }
    }

    public static SavedWorld Of(byte[] payload)
    {
        using var packed = new BrotliStream(new MemoryStream(payload), CompressionMode.Decompress);
        using var stream = new BufferedStream(packed, 1 << 16);
        return new(stream);
    }

    public void AddField(string kind, string field, Func<SavedThing, object?> value)
    {
        foreach (var known in Of(kind))
        {
            foreach (var thing in _things[known])
            {
                thing.Values.Add(value(thing));
            }
            known.Fields.Add(field);
        }
    }

    public void RenameField(string kind, string field, string name)
    {
        foreach (var known in Of(kind))
        {
            known.Fields[known.Fields.IndexOf(field)] = name;
        }
    }

    public void RenameKind(string kind, string name)
    {
        foreach (var known in Of(kind))
        {
            known.Name = name;
        }
    }

    /// <summary>Takes a component away from each entity.</summary>
    public void Drop(string kind) => _stores.RemoveAll(store => store.Things[0].Kind.Name == kind);

    public World Build(IReadOnlyList<ISystem> systems) => World.Restore(systems, _now, _nextId, _random, [.. _stores.Select(store =>
        ComponentStore.Make(DataShape.Find(store.Things[0].Kind.Name), store.Ids, [.. store.Things.Select(thing => Build(thing)!)]))]);

    private SavedKind[] Of(string name) => [.. _kinds.Where(kind => kind.Name == name)];

    private static object? Build(SavedThing? thing)
    {
        if (thing is null)
        {
            return null;
        }
        var type = DataShape.Find(thing.Kind.Name);
        var made = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var field in DataShape.Of(type))
        {
            var at = thing.Kind.Fields.IndexOf(field.Name);
            if (at < 0)
            {
                throw new InvalidDataException($"{type.Name} has the new field {field.Name}. An old save needs a step that adds it.");
            }
            field.Info.SetValue(made, Build(field.Form, field.Inner, thing.Values[at]));
        }
        return made;
    }

    private static object? Build(Form form, Type inner, object? value) => form switch
    {
        _ when value is null => null,
        Form.Number => ToNumber(inner, (long)value),
        Form.Text => (string)value,
        Form.Name => Enum.Parse(inner, (string)value),
        Form.Thing => Build((SavedThing)value),
        Form.Numbers => (int[])value,
        Form.Amounts => BuildAmounts(inner, (Dictionary<string, long>)value),
        _ => BuildList(inner, (object?[])value),
    };

    private static Array BuildList(Type inner, object?[] items)
    {
        var (form, type) = DataShape.FormOf(inner);
        var list = Array.CreateInstance(inner, items.Length);
        for (var i = 0; i < items.Length; i++)
        {
            list.SetValue(Build(form, type, items[i]), i);
        }
        return list;
    }

    private static int[] BuildAmounts(Type names, Dictionary<string, long> amounts)
    {
        var made = new int[Enum.GetValues(names).Cast<object>().Max(name => Convert.ToInt32(name, null)) + 1];
        foreach (var (name, amount) in amounts)
        {
            made[Convert.ToInt32(Enum.Parse(names, name), null)] = checked((int)amount);
        }
        return made;
    }

    private static object ToNumber(Type type, long value) =>
        type == typeof(int) ? checked((int)value)
        : type == typeof(long) ? value
        : type == typeof(bool) ? value != 0
        : type == typeof(ulong) ? unchecked((ulong)value)
        : Convert.ChangeType(value, type, null);

    private long Number()
    {
        ulong value = 0;
        for (var shift = 0; shift < 70; shift += 7)
        {
            var part = _stream.ReadByte();
            if (part < 0)
            {
                throw new EndOfStreamException();
            }
            value |= (ulong)(part & 127) << shift;
            if (part < 128)
            {
                return (long)(value >> 1) ^ -(long)(value & 1);
            }
        }
        throw new InvalidDataException("A number is too long.");
    }

    private int Length()
    {
        var length = Number();
        return length is >= -1 and <= LongestList ? (int)length : throw new InvalidDataException("A list is too long.");
    }

    private string Text()
    {
        var bytes = new byte[Length()];
        _stream.ReadExactly(bytes);
        return Encoding.UTF8.GetString(bytes);
    }

    // The kind with this number. A new number comes with the name and the fields.
    private SavedKind Kind(long number, bool isEnum)
    {
        if (number <= _kinds.Count)
        {
            return _kinds[(int)number - 1];
        }
        var kind = new SavedKind(Text());
        _kinds.Add(kind);
        _things.Add(kind, []);
        for (var fields = Length(); fields > 0; fields--)
        {
            kind.Fields.Add(Text());
            if (!isEnum)
            {
                var form = (Form)Number();
                kind.Forms.Add((form, form == Form.List ? (Form)Number() : form));
            }
        }
        return kind;
    }

    private SavedThing? Thing(int depth)
    {
        if (Number() is not (var number and not 0))
        {
            return null;
        }
        if (depth > Deepest)
        {
            throw new InvalidDataException("The save is too deep.");
        }
        var kind = Kind(number, false);
        var thing = new SavedThing(kind);
        foreach (var (form, inner) in kind.Forms)
        {
            thing.Values.Add(Value(form, inner, depth));
        }
        _things[kind].Add(thing);
        return thing;
    }

    private object? Value(Form form, Form inner, int depth)
    {
        switch (form)
        {
            case Form.Number:
                return Number();
            case Form.Text:
                return Number() == 0 ? null : Text();
            case Form.Name:
                return Number() is var number and not 0 ? Kind(number, true).Fields[(int)Number()] : null;
            case Form.Thing:
                return Thing(depth + 1);
            case Form.Numbers:
                return Numbers();
            case Form.Amounts:
                var amounts = new Dictionary<string, long>();
                for (var count = Length(); count > 0; count--)
                {
                    amounts.Add(Text(), Number());
                }
                return amounts;
            case Form.List:
                var length = Length();
                if (length < 0)
                {
                    return null;
                }
                List<object?> items = [];
                for (; length > 0; length--)
                {
                    items.Add(Value(inner, inner, depth));
                }
                return items.ToArray();
            default:
                throw new InvalidDataException("The save has an unknown form.");
        }
    }

    private int[]? Numbers()
    {
        var length = Length();
        if (length < 0)
        {
            return null;
        }
        var numbers = new int[length];
        var before = 0L;
        for (var i = 0; i < length; i++)
        {
            before += Number();
            numbers[i] = checked((int)before);
        }
        return numbers;
    }
}
