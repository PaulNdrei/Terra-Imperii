using Godot;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// `--paint-maps=folder` makes the picture of each real place for the page of a new game, and closes the game.
/// `bun run maps` uses it, so a new map gets its picture by itself.
/// </summary>
internal static class MapPictures
{
    public static bool Run(SceneTree tree)
    {
        if (Arguments.Value("paint-maps") is not { } folder)
        {
            return false;
        }
        var isGood = RealPlaces.Names.All(name =>
            LandMap.ImageOf(RealPlaces.PictureSide, LandPainter.Paint(NewGame.Create(GameChoices.At(name), []), RealPlaces.PictureSide)).SaveJpg(Path.Combine(folder, $"{name}.jpg"), 0.9f) == Error.Ok);
        GD.Print(isGood ? "MAPS painted" : "MAPS failed");
        Closing.Quit(tree, isGood ? 0 : 1);
        return true;
    }
}
