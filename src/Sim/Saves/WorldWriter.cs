using System.Text;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Saves;

/// <summary>
/// Writes a world as numbers. The first use of a kind also writes its name and its fields, so the save explains itself: a
/// newer game can read it without the old code. <see cref="WorldReader"/> reads it.
/// </summary>
internal sealed class WorldWriter(Stream stream)
{
    /// <summary>
    /// The enums with a value that some record keeps as a plain number: the act of a strike, and the notice of a lost piece
    /// of knowledge. Each save has their names, so an old game sees a new one also when only a number has it.
    /// </summary>
    public static readonly IReadOnlyList<Type> PlainNumbers = [typeof(Attack), typeof(Piece)];

    private readonly Dictionary<Type, int> _kinds = [];

    public void Write(World world)
    {
        Number(world.Now);
        Number(world.NextId);
        Number(unchecked((long)world.Random.State));
        var stores = world.Stores.Where(store => store.Count > 0).OrderBy(store => store.Name, StringComparer.Ordinal).ToArray();
        Number(stores.Length);
        foreach (var store in stores)
        {
            Number(store.Count);
            var before = 0;
            foreach (var (id, component) in store.Items())
            {
                Number(id - before);
                before = id;
                Thing(component);
            }
        }
        foreach (var type in PlainNumbers)
        {
            stream.WriteByte(1);
            Names(type);
        }
    }

    // Seven bits in each byte. The last bit of the number is its sign, so a small number is short.
    private void Number(long value)
    {
        var rest = unchecked((ulong)((value << 1) ^ (value >> 63)));
        for (; rest > 127; rest >>= 7)
        {
            stream.WriteByte((byte)(rest | 128));
        }
        stream.WriteByte((byte)rest);
    }

    private void Text(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        Number(bytes.Length);
        stream.Write(bytes);
    }

    // It is true for a kind that the save does not know yet.
    private bool Kind(Type type)
    {
        var isNew = _kinds.TryAdd(type, _kinds.Count + 1);
        Number(_kinds[type]);
        if (isNew)
        {
            Text(type.FullName!);
        }
        return isNew;
    }

    private void Thing(object? thing)
    {
        if (thing is null)
        {
            Number(0);
            return;
        }
        var fields = DataShape.Of(thing.GetType());
        if (Kind(thing.GetType()))
        {
            Number(fields.Length);
            foreach (var field in fields)
            {
                Text(field.Name);
                Number((int)field.Form);
                if (field.Form == Form.List)
                {
                    Number((int)DataShape.FormOf(field.Inner).Form);
                }
            }
        }
        foreach (var field in fields)
        {
            Value(field.Form, field.Inner, field.Info.GetValue(thing));
        }
    }

    private void Value(Form form, Type inner, object? value)
    {
        switch (form)
        {
            case Form.Number:
                Number(ToNumber(value!));
                break;
            case Form.Text:
                Number(value is null ? 0 : 1);
                if (value is string text)
                {
                    Text(text);
                }
                break;
            case Form.Name:
                Name(inner, value);
                break;
            case Form.Thing:
                Thing(value);
                break;
            case Form.List:
                List((Array?)value, inner);
                break;
            case Form.Numbers:
                Numbers((int[]?)value);
                break;
            case Form.Amounts:
                Amounts((int[])value!, inner);
                break;
        }
    }

    private void Name(Type type, object? value)
    {
        if (value is null)
        {
            Number(0);
            return;
        }
        Names(type);
        Place(type, value);
    }

    private void Names(Type type)
    {
        if (!Kind(type))
        {
            return;
        }
        var names = Enum.GetNames(type);
        Number(names.Length);
        foreach (var name in names)
        {
            Text(name);
        }
    }

    private void Place(Type type, object value) =>
        Number(Array.IndexOf(Enum.GetNames(type), Enum.GetName(type, value) ?? throw new InvalidDataException($"{type.Name} has no name for {value}.")));

    private void List(Array? list, Type inner)
    {
        Number(list?.Length ?? -1);
        var (form, type) = DataShape.FormOf(inner);
        foreach (var item in list ?? Array.Empty<object>())
        {
            Value(form, type, item);
        }
    }

    // Each number is the change from the one before. The heights of a land change slowly, so the file is much smaller.
    private void Numbers(int[]? list)
    {
        Number(list?.Length ?? -1);
        var before = 0L;
        foreach (var item in list ?? [])
        {
            Number(item - before);
            before = item;
        }
    }

    private void Amounts(int[] amounts, Type names)
    {
        var values = Enum.GetValues(names).Cast<object>().Where(name => Convert.ToInt32(name, null) < amounts.Length && amounts[Convert.ToInt32(name, null)] != 0).ToArray();
        Names(names);
        Number(values.Length);
        foreach (var name in values)
        {
            Place(names, name);
            Number(amounts[Convert.ToInt32(name, null)]);
        }
    }

    private static long ToNumber(object value) => value switch
    {
        int number => number,
        long number => number,
        bool yes => yes ? 1 : 0,
        byte number => number,
        ulong number => unchecked((long)number),
        _ => Convert.ToInt64(value, null),
    };
}
