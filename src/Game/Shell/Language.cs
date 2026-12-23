using Godot;
using Terra.Play.Words;
using Terra.Sim.Civilizations;

namespace Terra.Game.Shell;

/// <summary>
/// The words of the screen, in the language that the player chose, or else of the computer. `--language=es` chooses
/// another one. A change needs a new scene, because each panel keeps its words.
/// </summary>
internal static class Language
{
    public static Texts Texts { get; private set; } = Load(
        Arguments.Value("language") ?? (Texts.Languages.Contains(Settings.Text("game", "language")) ? Settings.Text("game", "language") : Texts.Choose(OS.GetLocale())));

    /// <summary>Some things have another name in a city of another civilization.</summary>
    public static void Speak(Civilization civilization) => Texts = Texts.In(civilization);

    /// <summary>The next language of the list.</summary>
    public static void Turn()
    {
        var at = Texts.Languages.ToList().IndexOf(Texts.Language);
        Texts = Load(Texts.Languages[(at + 1) % Texts.Languages.Count]);
        Settings.Set("game", "language", Texts.Language);
    }

    private static Texts Load(string language)
    {
        var texts = Texts.Load(language);
        (texts.Chosen, texts.Printed) = (Keyboard.Choice, Keyboard.Printed);
        return texts;
    }
}
