using System.Text.Json;
using Godot;

namespace Terra.Game.People;

/// <summary>Reads the animations of the people into plain numbers.</summary>
internal static class ClipReader
{
    // The city and the pictures of the buttons each have a crowd, and this takes long. The clips are plain numbers, so
    // the engine can close while they are here.
    private static Dictionary<string, Clip>? _clips;

    /// <summary>`order` gives the number of our bone for each bone of the engine, and `facts` is from the art script.</summary>
    public static Dictionary<string, Clip> Read(AnimationPlayer player, Skeleton3D skeleton, int[] order, string facts)
    {
        if (_clips is not null)
        {
            return _clips;
        }
        using var document = JsonDocument.Parse(facts);
        var bones = new BoneFrames(skeleton, order, Bones.Count, Bones.Movable);
        return _clips = document.RootElement.EnumerateObject().ToDictionary(fact => fact.Name, fact => ReadClip(player.GetAnimation(fact.Name), bones, fact));
    }

    private static Clip ReadClip(Animation animation, BoneFrames bones, JsonProperty fact)
    {
        var frames = BoneFrames.CountOf(animation);
        var fights = fact.Value.TryGetProperty("grip", out var grip);
        float Share(string name) => fact.Value.TryGetProperty(name, out var share) ? share.GetSingle() : 2;
        string? Word(string name) => fact.Value.TryGetProperty(name, out var word) ? word.GetString() : null;
        var clip = new Clip(fact.Name, (float)animation.Length, fact.Value.GetProperty("loop").GetBoolean(), fact.Value.GetProperty("stride").GetSingle(), frames)
        {
            Kind = Word("kind") ?? fact.Name,
            Who = Word("who"),
            Fights = fights,
            Grip = fights ? (grip[0].GetSingle(), grip[1].GetSingle()) : default,
            Arrow = Share("arrow"),
            String = Share("string"),
            Lands = Share("lands"),
        };
        bones.Read(animation, clip.Turns, clip.Places);
        return clip;
    }
}
