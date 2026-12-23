using Terra.Sim.Saves;

namespace Terra.Sim.Tests.Saves;

// The names of a format as text: each record with its fields, and each enum with its values. Git joins the new names of
// two branches in it, and it cannot do that with a save.
internal sealed record NameList(string Kind, bool IsEnum, string[] Names)
{
    // The kinds of this save, with the names only.
    public static NameList[] Of(SavedWorld saved) => [.. saved.Kinds.Select(kind => new NameList(kind.Name, kind.IsEnum, [.. kind.Fields])).OrderBy(kind => kind.Kind, StringComparer.Ordinal)];

    // Each field also says its form and its type, as the rules have them now. Another form needs a step too.
    public static NameList[] WithForms(NameList[] rules) =>
        [.. rules.Select(kind => kind.IsEnum ? kind : kind with { Names = [.. DataShape.Of(DataShape.Find(kind.Kind)).Select(Text)] })];

    public static string[] Write(NameList[] kinds) =>
        [.. kinds.SelectMany(kind => kind.Names.Order(StringComparer.Ordinal).Select(name => $"  {name}").Prepend($"{(kind.IsEnum ? "enum" : "record")} {kind.Kind}"))];

    public static NameList[] Read(IEnumerable<string> lines)
    {
        List<NameList> kinds = [];
        foreach (var line in lines)
        {
            if (line.StartsWith("  ", StringComparison.Ordinal))
            {
                kinds[^1] = kinds[^1] with { Names = [.. kinds[^1].Names, line.Trim()] };
                continue;
            }
            var words = line.Split(' ');
            kinds.Add(new(words[1], words[0] == "enum", []));
        }
        return [.. kinds];
    }

    // A save with these names and no things. The steps can change it.
    public static SavedWorld ToSave(NameList[] kinds)
    {
        var saved = new SavedWorld(0, 1, 1);
        foreach (var kind in kinds)
        {
            var known = new SavedKind(kind.Kind, kind.IsEnum);
            known.Fields.AddRange(kind.Names.Select(name => name.Split(' ')[0]));
            saved.Kinds.Add(known);
            saved.Things.Add(known, []);
        }
        return saved;
    }

    // Why the rules cannot open a save with the old names. New kinds, new values and lost fields are no problem.
    public static string[] Problems(NameList[] old, NameList[] rules) =>
    [
        .. old.SelectMany(kind => rules.FirstOrDefault(other => (other.Kind, other.IsEnum) == (kind.Kind, kind.IsEnum)) is not { } now
            ? [$"The rules have no {kind.Kind}."]
            : kind.IsEnum
                ? kind.Names.Except(now.Names).Select(name => $"{kind.Kind} has no {name}.")
                : now.Names.Except(kind.Names).Select(name => $"{kind.Kind} has the new field {name}.")),
    ];

    private static string Text(DataField field)
    {
        var (form, type) = field.Form == Form.List ? DataShape.FormOf(field.Inner) : (field.Form, field.Inner);
        return $"{field.Name}{(field.Form == Form.List ? " List" : "")} {form}{(type.Assembly == typeof(DataShape).Assembly ? $" {type.FullName}" : "")}";
    }
}
