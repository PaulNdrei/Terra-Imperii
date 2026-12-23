namespace Terra.Sim.Saves;

/// <summary>
/// How an old save becomes a new one. The first step makes format 2 of format 1, and so on. Never change a step that a
/// release has. A new component or a new good needs no step. A new field, or another name, needs one.
/// </summary>
internal static class SaveSteps
{
    public static readonly IReadOnlyList<Action<SavedWorld>> All = [];

    /// <summary>The format that this game writes.</summary>
    public static int Newest => All.Count + 1;
}
