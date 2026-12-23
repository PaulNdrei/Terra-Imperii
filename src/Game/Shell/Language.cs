using Godot;
using Terra.Play.Words;

namespace Terra.Game.Shell;

/// <summary>The words of the screen, in the language of the computer. `--language=es` chooses another one.</summary>
internal static class Language
{
    public static Texts Texts { get; } = Texts.Load(Arguments.Value("language") ?? Texts.Choose(OS.GetLocale()));
}
