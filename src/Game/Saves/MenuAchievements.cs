using Godot;
using Terra.Game.Achievements;
using Terra.Game.Interface;
using Terra.Play.Achievements;
using Terra.Sim.Achievements;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Saves;

/// <summary>The pages of the achievements: the ones of this city, the ones of all games, and a win.</summary>
internal abstract partial class MenuLayer
{
    /// <param name="city">The city of this game, or null in the start menu.</param>
    protected void ShowAchievements(SimWorld? city) => ShowAchievements(city, city is null);

    // The answer to an export or an import takes the place of the help. The page is so high that a message below it would
    // cover the buttons.
    private void ShowAchievements(SimWorld? city, bool isAll, string? answer = null)
    {
        var keeper = PlayerProfile.Keeper;
        keeper.Refresh();
        List<Control> buttons = [Choice("menu.back", () => Go(ShowFirst))];
        if (city is not null)
        {
            buttons.Add(Choice(isAll ? "menu.achievements.city" : "menu.achievements.all", () => Go(() => ShowAchievements(city, !isAll))));
        }

        void Answer(string file, Func<string, string> work)
        {
            // Outside the page, because the menu can show the same page again.
            var words = Try(() => work(file));
            Go(() => ShowAchievements(city, true, words));
        }

        if (isAll)
        {
            buttons.Add(Choice("menu.achievements.export", () => Ask(FileDialog.FileModeEnum.SaveFile, ProfileFile.Extension, file => Answer(file, Export), "achievements.file", "terra-imperii-achievements")));
        }
        if (isAll && keeper.CanKeep)
        {
            buttons.Add(Choice("menu.achievements.import", () => Ask(FileDialog.FileModeEnum.OpenFile, ProfileFile.Extension, file => Answer(file, Import), "achievements.file")));
        }

        string Export(string file)
        {
            keeper.Export(file.EndsWith(ProfileFile.Extension, StringComparison.OrdinalIgnoreCase) ? file : file + ProfileFile.Extension);
            return Texts["achievements.exported"];
        }

        string Import(string file)
        {
            keeper.Import(file);
            return Texts["achievements.imported", keeper.Now.Count];
        }

        foreach (var button in buttons)
        {
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        Page(
            Texts["menu.achievements"],
            Centered(Style.Text(answer ?? Texts[isAll ? "achievements.all.help" : "achievements.help"], Style.Body, answer is null ? Style.SoftInk : Style.TerracottaDark)),
            new AchievementPage(isAll ? null : city, keeper.Now, Texts),
            Style.Row(10, [.. buttons]));
    }

    /// <summary>The player won. The city goes on, so the first button goes back to it.</summary>
    protected void WinPage(IReadOnlyList<Branch> branches, string city, Action goOn, Action showAll) => Page(
        Texts["win.title"],
        new Medal(150, true),
        Centered(Style.Paragraph(AchievementWords.Win(Texts, city, branches), PageWidth, Style.Lead)),
        Centered(Style.Paragraph(Texts["win.stay"], PageWidth, Style.Body, Style.SoftInk)),
        Choice("menu.win.go-on", goOn, Style.Head, true),
        Choice("menu.achievements", showAll));

    private static string Try(Func<string> work)
    {
        try
        {
            return work();
        }
        catch (InvalidDataException)
        {
            return Texts["achievements.damaged"];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The achievements did not go to the disk or come from it: {error.Message}");
            return Texts["achievements.failed"];
        }
    }
}
