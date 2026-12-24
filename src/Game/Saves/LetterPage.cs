using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Saves;

/// <summary>The page of the size of the letters. The page itself shows the size at once.</summary>
internal abstract partial class MenuLayer
{
    protected void ShowLetters()
    {
        var sizes = Enum.GetValues<LetterSize>();
        var buttons = sizes.Select(size =>
        {
            var button = Choice($"letters.{size}", () => TakeLetters(size), 22, Letters.Shown == size);
            button.Disabled = !Letters.HasRoom(size);
            return button;
        });
        Page(
            Texts["menu.letters"],
            [
                .. buttons,
                Style.Paragraph(Texts[sizes.All(Letters.HasRoom) ? "letters.help" : "letters.no-room"], PageWidth, Style.Body, Style.SoftInk),
                Choice("menu.back", () => Go(ShowOptions)),
            ]);
    }

    private void TakeLetters(LetterSize size)
    {
        Letters.Change(size);
        Go(ShowLetters);
        Stay($"letters.{size}");
    }
}
