using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;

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
            // The amounts of the goods need one number for each good.
            var items = Array.CreateInstance(type.GetElementType()!, Goods.GoodKinds.Count);
            for (var i = 0; i < items.Length; i++)
            {
                items.SetValue(Of(type.GetElementType()!, ref number), i);
            }
            return items;
        }
        if (type.IsAbstract)
        {
            type = type.Assembly.GetTypes().Last(other => other.BaseType == type);
        }
        var thing = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var field in Fields(type))
        {
            field.SetValue(thing, Of(Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType, ref number));
        }
        return thing;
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
