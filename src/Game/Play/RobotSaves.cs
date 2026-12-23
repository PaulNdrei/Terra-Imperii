using Godot;
using Terra.Game.Interface;
using Terra.Game.Saves;

namespace Terra.Game.Play;

/// <summary>What the robot does with saves and menus.</summary>
internal sealed partial class Robot
{
    private static (long Tick, ulong Hash) _remembered;

    private async Task<bool> DoSave(string[] words)
    {
        switch (words[0])
        {
            case "remember":
                _remembered = (play.World.Now, play.World.StateHash());
                return true;
            case "disk":
                Disk(words[1] == "full");
                return true;
            case "close":
                // As the X of the window.
                GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest);
                await Frames(4);
                return true;
            case "reload":
                // The next game comes. This robot goes away with its scene.
                await Seconds(60);
                throw new InvalidOperationException("The other game did not come.");
            default:
                return false;
        }
    }

    // A file in the place of the folder: each save fails, as on a full disk.
    private static void Disk(bool isFull)
    {
        var folder = Session.Folder.Path;
        if (isFull)
        {
            Directory.CreateDirectory(folder);
            Directory.Move(folder, $"{folder}-away");
            File.WriteAllText(folder, "");
            return;
        }
        File.Delete(folder);
        Directory.Move($"{folder}-away", folder);
    }

    private bool? IsSaveTrue(string what, int number) => what switch
    {
        "saves" => Session.Folder.List().Count == number,
        "same" => (play.World.Now, play.World.StateHash()) == _remembered,
        "saved" => GetParent().GetChildren().OfType<SaveKeeper>().Single().Written >= number,
        "menu" => GetTree().Root.FindChildren("*", owned: false).OfType<MenuLayer>().Any(menu => menu.Visible) == (number > 0),
        _ => null,
    };

    private Vector2 MenuButton(string key) =>
        GetTree().Root.FindChildren("*", owned: false).OfType<StoneButton>().FirstOrDefault(button => button.Key == key && button.IsVisibleInTree())?.GetGlobalRect().GetCenter()
        ?? throw new InvalidOperationException($"No menu has {key}.");
}
