using System.Collections.Concurrent;
using System.Reflection;

namespace Terra.Sim.Saves;

/// <summary>How the save writes a value.</summary>
internal enum Form : byte
{
    /// <summary>Each whole number and each yes or no. An int can become a long later with no step.</summary>
    Number,
    Text,

    /// <summary>A value of an enum, by its name.</summary>
    Name,

    /// <summary>A record or a struct, or nothing. The value itself says which kind it is.</summary>
    Thing,
    List,
    Numbers,

    /// <summary>See <see cref="ByNameAttribute"/>.</summary>
    Amounts,
}

/// <summary>One field of a kind, as the program has it now.</summary>
internal sealed record DataField(string Name, FieldInfo Info, Form Form, Type Inner);

/// <summary>
/// The fields of a record. It reads them from the program, so a new component needs no code for the save. It also reads
/// the private fields: they are the state.
/// </summary>
internal static class DataShape
{
    private static readonly ConcurrentDictionary<Type, DataField[]> Known = new();

    public static DataField[] Of(Type type) => Known.GetOrAdd(type, Read);

    /// <summary>The type of a name in a save. A save can only make the plain data of the rules.</summary>
    public static Type Find(string name) =>
        typeof(DataShape).Assembly.GetType(name) is { IsAbstract: false } type && !typeof(Core.ISystem).IsAssignableFrom(type)
            ? type
            : throw new UnknownNameException($"The rules have no {name}. A step must rename or drop it.");

    public static (Form Form, Type Inner) FormOf(Type type)
    {
        var plain = Nullable.GetUnderlyingType(type) ?? type;
        return plain switch
        {
            { IsEnum: true } => (Form.Name, plain),
            _ when plain == typeof(string) => (Form.Text, plain),
            { IsPrimitive: true } when plain != type => throw new NotSupportedException($"A save cannot keep an optional {plain.Name}."),
            _ when plain == typeof(int) || plain == typeof(long) || plain == typeof(ulong) || plain == typeof(uint) || plain == typeof(byte)
                || plain == typeof(short) || plain == typeof(ushort) || plain == typeof(bool) => (Form.Number, plain),
            { IsArray: true } when plain == typeof(int[]) => (Form.Numbers, typeof(int)),
            { IsArray: true } when !plain.GetElementType()!.IsArray => (Form.List, plain.GetElementType()!),
            _ when plain.Assembly == typeof(DataShape).Assembly && !plain.IsInterface => (Form.Thing, plain),
            _ => throw new NotSupportedException($"A save cannot keep a {type}. Use numbers, texts, enums, records and arrays."),
        };
    }

    private static DataField[] Read(Type type)
    {
        List<DataField> fields = [];
        for (var level = type; level is not null && level != typeof(object); level = level.BaseType)
        {
            foreach (var info in level.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                // A property has a field with the name "<Load>k__BackingField".
                var name = info.Name[0] == '<' ? info.Name[1..info.Name.IndexOf('>')] : info.Name;
                var (form, inner) = info.GetCustomAttribute<ByNameAttribute>() is { } byName
                    ? (Form.Amounts, byName.Names)
                    : FormOf(info.FieldType);
                fields.Add(new(name, info, form, inner));
            }
        }
        return [.. fields.OrderBy(field => field.Name, StringComparer.Ordinal)];
    }
}
