using System.Text;
using Terra.Sim.Core;

namespace Terra.Sim.Saves;

/// <summary>
/// Reads what <see cref="WorldWriter"/> wrote. A file can come from another person, and some bytes of a packed file can
/// ask for a lot of memory. So the reader counts what it makes, and it stops at a limit.
/// </summary>
internal sealed class WorldReader(Stream stream)
{
    /// <summary>The most bytes of memory for an open save. A city of 100 people needs less than a tenth of it.</summary>
    public const long MostMemory = 600_000_000;

    /// <summary>The highest number of an entity. A game makes about one in each tick, so this is years of play.</summary>
    public const int MostEntities = 1 << 28;

    private const int Deepest = 40;
    private const int MostNumbered = 100;
    private const int LongestText = 10_000;

    // About how much memory an object, a list and a place in a list take.
    private const int ObjectSize = 100;
    private const int ValueSize = 40;

    private long _left = MostMemory;
    private SavedWorld _world = null!;

    public SavedWorld Read()
    {
        _world = new(Number(), checked((int)Number()), unchecked((ulong)Number()));
        if (_world.Now is < 0 or > SaveHeader.Latest || _world.NextId is < 1 or > MostEntities)
        {
            throw new InvalidDataException("The time or the next number is wrong.");
        }
        for (var stores = Number(); stores > 0; stores--)
        {
            Need(ObjectSize);
            var (ids, things) = (new List<int>(), new List<SavedThing>());
            for (var count = Number(); count > 0; count--)
            {
                // The numbers go up, so each entity has the component once.
                var id = checked((ids.Count > 0 ? ids[^1] : 0) + Number());
                if (id <= (ids.Count > 0 ? ids[^1] : 0) || id >= _world.NextId)
                {
                    throw new InvalidDataException("The number of an entity is wrong.");
                }
                Need(ComponentStore.BytesFor(ids.Count > 0 ? ids[^1] : 0, (int)id));
                ids.Add((int)id);
                things.Add(Thing(0) ?? throw new InvalidDataException("A component is missing."));
            }
            _world.Stores.Add(things.Count > 0 ? (ids, things) : throw new InvalidDataException("A list of components is empty."));
        }

        // The enums of WorldWriter.PlainNumbers. An old save ends before them. A known kind takes no memory, so the limit of
        // the memory does not end this list.
        for (var left = MostNumbered; stream.ReadByte() == 1; left--)
        {
            if (left == 0)
            {
                throw new InvalidDataException("The save names too many enums.");
            }
            Kind(Number(), true);
        }
        return _world;
    }

    private void Need(long bytes)
    {
        _left -= bytes;
        if (_left < 0)
        {
            throw new InvalidDataException("The save is too large.");
        }
    }

    private long Number()
    {
        ulong value = 0;
        for (var shift = 0; shift < 70; shift += 7)
        {
            var part = stream.ReadByte();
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

    // The memory of the whole list, before it exists. The length is -1 for no list.
    private int Length(int size)
    {
        var length = Number();
        if (length is < -1 or > int.MaxValue)
        {
            throw new InvalidDataException("A length is wrong.");
        }
        Need(ObjectSize + (length * size));
        return (int)length;
    }

    private string Text()
    {
        var length = Length(2);
        if (length is < 0 or > LongestText)
        {
            throw new InvalidDataException("The length of a text is wrong.");
        }
        var bytes = new byte[length];
        stream.ReadExactly(bytes);
        return Encoding.UTF8.GetString(bytes);
    }

    // The kind with this number. A new number comes with the name and the fields.
    private SavedKind Kind(long number, bool isEnum)
    {
        if (number <= _world.Kinds.Count)
        {
            var known = _world.Kinds[(int)number - 1];
            return known.IsEnum == isEnum ? known : throw new InvalidDataException($"{known.Name} is in the wrong place.");
        }
        Need(ObjectSize);
        var kind = new SavedKind(Text(), isEnum);
        _world.Kinds.Add(kind);
        _world.Things.Add(kind, []);
        for (var fields = Length(ValueSize); fields > 0; fields--)
        {
            kind.Fields.Add(Text());
            if (!isEnum)
            {
                var form = (Form)Number();
                kind.Forms.Add((form, form == Form.List ? Inner() : form));
            }
        }
        return kind;
    }

    // A list of lists would have no end. The writer never makes one.
    private Form Inner() => (Form)Number() is not Form.List and var inner ? inner : throw new InvalidDataException("A list has lists.");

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
        Need(ObjectSize + ((long)kind.Forms.Count * ValueSize));
        var thing = new SavedThing(kind);
        foreach (var (form, inner) in kind.Forms)
        {
            thing.Values.Add(Value(form, inner, depth));
        }
        _world.Things[kind].Add(thing);
        return thing;
    }

    private object? Value(Form form, Form inner, int depth) => form switch
    {
        Form.Number => Number(),
        Form.Text => Number() == 0 ? null : Text(),
        Form.Name => Number() is var number and not 0 ? Name(Kind(number, true)) : null,
        Form.Thing => Thing(depth + 1),
        Form.Numbers => Numbers(),
        Form.Amounts => Amounts(),
        Form.List => List(inner, depth),
        _ => throw new UnknownNameException("The save has an unknown form."),
    };

    private SavedName Name(SavedKind kind)
    {
        var at = Number();
        return at >= 0 && at < kind.Fields.Count ? new(kind, (int)at) : throw new InvalidDataException($"{kind.Name} has no value {at}.");
    }

    private SavedAmounts Amounts()
    {
        var kind = Kind(Number(), true);
        var items = new (SavedName, long)[Length(2 * ValueSize)];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = (Name(kind), Number());
        }
        return new(items);
    }

    private object?[]? List(Form inner, int depth)
    {
        var length = Length(ValueSize);
        if (length < 0)
        {
            return null;
        }
        var items = new object?[length];
        for (var i = 0; i < length; i++)
        {
            items[i] = Value(inner, inner, depth);
        }
        return items;
    }

    private int[]? Numbers()
    {
        var length = Length(sizeof(int));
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
