using Godot;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// `--paint-maps=folder` draws the map and the small picture of each real place for the page of a new game, and closes the game.
/// `bun run maps` uses it, so a new place gets its pictures by itself.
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
        {
            var drawing = new LandDrawing(NewGame.Create(GameChoices.At(name), []));
            bool Save(byte[] pixels, string file) => LandMap.ImageOf(pixels).SaveWebp(Path.Combine(folder, file), true, 0.88f) == Error.Ok;
            return RealPlaces.Styles.All(style => RealPlaces.FileOf(name, style) is var file
                && Save(drawing.Large(style), $"{file}.webp") && Save(drawing.Small(style), $"{file}-small.webp"));
        });
        GD.Print(isGood ? "MAPS painted" : "MAPS failed");
        Closing.Quit(tree, isGood ? 0 : 1);
        return true;
    }
}
