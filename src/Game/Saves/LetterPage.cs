using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Saves;

/// <summary>The topic of the size of the letters. The page itself shows the size at once.</summary>
internal abstract partial class MenuLayer
{
    protected void ShowLetters() => SettingsPage(
        "menu.letters",
        [
            Group(
                "menu.letters",
                Help(Enum.GetValues<LetterSize>().All(Letters.HasRoom) ? "letters.help" : "letters.no-room"),
                [.. Enum.GetValues<LetterSize>().Select(size => Pick($"letters.{size}", () => TakeLetters(size), Letters.Shown == size, Letters.HasRoom(size) ? "" : Texts["letters.no-room"]))]),
        ]);

    private void TakeLetters(LetterSize size)
    {
        Letters.Change(size);
        Go(ShowLetters);
        Stay($"letters.{size}");
    }
}
