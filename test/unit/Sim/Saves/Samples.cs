using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Terra.Sim.Saves;

namespace Terra.Sim.Tests.Saves;

// Fills a record with numbers that are all different, and writes all its fields as text. It knows no type by name, so a
// new component needs nothing here.
internal static class Samples
{
    public static object Of(Type type, ref int number)
    {
        number++;
        if (type == typeof(string))
        {
            return $"text {number}";
        }
        if (type.IsEnum)
        {
            var values = Enum.GetValues(type);
            return values.GetValue(number % values.Length)!;
        }
        if (type == typeof(bool))
        {
            return true;
        }
        if (type.IsPrimitive)
        {
            // A large negative number shows a field that is saved too short.
            var isLong = type == typeof(long);
            return type == typeof(byte) ? (byte)number : isLong ? -number * 10_000_000_000L : Convert.ChangeType(type == typeof(int) ? -number * 1_000_000 : number, type, null);
        }
        if (type.IsArray)
        {
            return List(type, 8, ref number);
        }
        if (type.IsAbstract)
        {
            type = type.Assembly.GetTypes().Last(other => other.BaseType == type);
        }
        var thing = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var field in Fields(type))
        {
            // A list by name needs one number for each name.
            field.SetValue(thing, field.GetCustomAttribute<ByNameAttribute>() is { } byName
                ? List(field.FieldType, Enum.GetValues(byName.Names).Length, ref number)
                : Of(Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType, ref number));
        }
        return thing;
    }

    private static Array List(Type type, int length, ref int number)
    {
        var items = Array.CreateInstance(type.GetElementType()!, length);
        for (var i = 0; i < items.Length; i++)
        {
            items.SetValue(Of(type.GetElementType()!, ref number), i);
        }
        return items;
    }

    public static string Text(object? thing) => thing switch
    {
        null => "null",
        string or Enum => $"{thing}",
        _ when thing.GetType().IsPrimitive => $"{thing}",
        Array items => $"[{string.Join(' ', ((IEnumerable)items).Cast<object?>().Select(Text))}]",
        _ => $"{thing.GetType().Name}({string.Join(' ', Fields(thing.GetType()).Select(field => $"{field.Name}={Text(field.GetValue(thing))}"))})",
    };

    private static IEnumerable<FieldInfo> Fields(Type? type) => type is null || type == typeof(object)
        ? []
        : Fields(type.BaseType).Concat(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
}
