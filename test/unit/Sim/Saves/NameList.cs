using Terra.Sim.Saves;

namespace Terra.Sim.Tests.Saves;

// The names of a format as text: each record with its fields, and each enum with its values. Git joins the new names of
// two branches in it, and it cannot do that with a save.
internal sealed record NameList(string Kind, bool IsEnum, string[] Names)
{
    private const int Deepest = 5;

    // The kinds of this save, with the names only.
    public static NameList[] Of(SavedWorld saved) => [.. saved.Kinds.Select(kind => new NameList(kind.Name, kind.IsEnum, [.. kind.Fields])).OrderBy(kind => kind.Kind, StringComparer.Ordinal)];

    // Each field also says its form and its type, as the rules have them now. Another form needs a step too. A value that a
    // record keeps as a number says this number.
    public static NameList[] WithForms(NameList[] rules) =>
        [.. rules.Select(kind => kind.IsEnum ? Numbered(kind) : kind with { Names = [.. DataShape.Of(DataShape.Find(kind.Kind)).Select(Text)] })];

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

    // A save with one thing of each record, in the forms of the list. So the steps and the rules work with real values.
    public static SavedWorld ToSave(NameList[] kinds)
    {
        var saved = new SavedWorld(0, kinds.Length + 1, 1);
        foreach (var kind in kinds)
        {
            var known = new SavedKind(kind.Kind, kind.IsEnum);
            known.Fields.AddRange(kind.Names.Select(name => name.Split(' ')[0]));
            saved.Kinds.Add(known);
            saved.Things.Add(known, []);
        }
        for (var i = 0; i < kinds.Length; i++)
        {
            if (!kinds[i].IsEnum)
            {
                saved.Stores.Add(([i + 1], [Thing(saved, kinds, kinds[i].Kind, 0)!]));
            }
        }
        return saved;
    }

    // The enums that a record keeps as a number: the names after the steps, with the numbers from before them.
    public static NameList[] Numbers(NameList[] listed, SavedKind[] kinds) =>
    [
        .. listed.Zip(kinds).Where(pair => pair.First.IsEnum && pair.First.Names.Any(name => name.Contains(' ')))
            .Select(pair => new NameList(pair.Second.Name, true, [.. pair.First.Names.Zip(pair.Second.Fields, (old, name) => $"{name} {old.Split(' ')[1]}")])),
    ];

    // Why the rules cannot open a save with the old names. New kinds and new values are no problem. A lost field needs a step
    // that drops it: else its old value comes back with the next field of this name.
    public static string[] Problems(NameList[] old, NameList[] rules) =>
    [
        .. old.SelectMany(kind => rules.FirstOrDefault(other => (other.Kind, other.IsEnum) == (kind.Kind, kind.IsEnum)) is not { } now
            ? [$"The rules have no {kind.Kind}."]
            : kind.IsEnum
                ? kind.Names.Except(now.Names).Select(name => $"{kind.Kind} has no {name}.")
                : now.Names.Except(kind.Names).Select(name => $"{kind.Kind} has the new field {name}.")
                    .Concat(kind.Names.Except(now.Names).Select(name => $"{kind.Kind} has no field {name}."))),
    ];

    // An abstract kind has no line of its own, and a kind can hold itself. Both are nothing here.
    private static SavedThing? Thing(SavedWorld saved, NameList[] kinds, string name, int depth)
    {
        var at = Array.FindIndex(kinds, kind => kind.Kind == name);
        if (at < 0 || depth > Deepest)
        {
            return null;
        }
        var thing = new SavedThing(saved.Kinds[at]);
        thing.Values.AddRange(kinds[at].Names.Select(line => Value(saved, kinds, line.Split(' ')[1..], depth)));
        saved.Things[thing.Kind].Add(thing);
        return thing;
    }

    private static object? Value(SavedWorld saved, NameList[] kinds, string[] form, int depth) => Enum.Parse<Form>(form[0]) switch
    {
        Form.Number => 1L,
        Form.Text => "text",
        Form.Name => First(saved, form[1]),
        Form.Thing => Thing(saved, kinds, form[1], depth + 1),
        Form.Numbers => (int[])[1],
        Form.Amounts => new SavedAmounts([(First(saved, form[1]), 1)]),
        _ => (object?[])[Value(saved, kinds, form[1..], depth)],
    };

    private static SavedName First(SavedWorld saved, string type) => new(saved.Kinds.Single(kind => kind.Name == type), 0);

    private static NameList Numbered(NameList kind) => !WorldWriter.PlainNumbers.Contains(DataShape.Find(kind.Kind)) ? kind
        : kind with { Names = [.. kind.Names.Select(name => $"{name} {Enum.Format(DataShape.Find(kind.Kind), Enum.Parse(DataShape.Find(kind.Kind), name), "d")}")] };

    private static string Text(DataField field)
    {
        var (form, type) = field.Form == Form.List ? DataShape.FormOf(field.Inner) : (field.Form, field.Inner);
        return $"{field.Name}{(field.Form == Form.List ? " List" : "")} {form}{(type.Assembly == typeof(DataShape).Assembly ? $" {type.FullName}" : "")}";
    }
}
