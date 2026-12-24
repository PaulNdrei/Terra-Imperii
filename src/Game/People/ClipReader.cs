using System.Text.Json;
using Godot;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Reads the animations of the people into plain numbers.</summary>
internal static class ClipReader
{
    private const float FramesPerSecond = 30;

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
        var bones = new Skeleton(skeleton, order);
        return _clips = document.RootElement.EnumerateObject().ToDictionary(fact => fact.Name, fact => ReadClip(player.GetAnimation(fact.Name), bones, fact));
    }

    private static Clip ReadClip(Animation animation, Skeleton bones, JsonProperty fact)
    {
        var frames = Mathf.RoundToInt(animation.Length * FramesPerSecond) + 1;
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
        var tracks = Enumerable.Range(0, animation.GetTrackCount())
            .Select(track => new Track(track, bones.Find(animation.TrackGetPath(track).GetConcatenatedSubNames()), animation.TrackGetType(track)))
            .ToArray();
        for (var frame = 0; frame < frames; frame++)
        {
            ReadFrame(animation, tracks, bones, clip, frame);
        }
        return clip;
    }

    // The file has the turns of the engine. The rig wants the difference with the rest pose, in the space of the body.
    private static void ReadFrame(Animation animation, Track[] tracks, Skeleton bones, Clip clip, int frame)
    {
        var time = Math.Min(frame / FramesPerSecond, animation.Length);
        var poses = (Transform3D[])bones.Rests.Clone();
        foreach (var track in tracks)
        {
            if (track.Type == Animation.TrackType.Rotation3D)
            {
                poses[track.Bone].Basis = new Basis(animation.RotationTrackInterpolate(track.Number, time));
            }
            else if (track.Type == Animation.TrackType.Position3D)
            {
                poses[track.Bone].Origin = animation.PositionTrackInterpolate(track.Number, time);
            }
        }

        // The engine lists a parent before its children.
        var turns = new Godot.Quaternion[poses.Length];
        for (var bone = 0; bone < poses.Length; bone++)
        {
            var parent = bones.Parents[bone];
            if (parent >= 0)
            {
                poses[bone] = poses[parent] * poses[bone];
            }
            turns[bone] = (poses[bone].Basis.GetRotationQuaternion() * bones.Back[bone]).Normalized();
            var number = bones.Order[bone];
            if (number < 0)
            {
                continue;
            }
            var above = parent < 0 ? Godot.Quaternion.Identity : turns[parent].Inverse();
            var own = (above * turns[bone]).Normalized();
            clip.Turns[(frame * Bones.Count) + number] = new Quaternion(own.X, own.Y, own.Z, own.W);
            var movable = Array.IndexOf(Bones.Movable, number);
            if (movable >= 0)
            {
                var from = parent < 0 ? Godot.Vector3.Zero : poses[parent].Origin;
                var place = above * (poses[bone].Origin - from);
                clip.Places[(frame * Bones.Movable.Length) + movable] = new Vector3(place.X, place.Y, place.Z);
            }
        }
    }

    private readonly record struct Track(int Number, int Bone, Animation.TrackType Type);

    /// <summary>What each frame needs of the skeleton. A question to the engine is slow, so each one happens once.</summary>
    private sealed class Skeleton(Skeleton3D skeleton, int[] order)
    {
        public int[] Order { get; } = order;

        public int[] Parents { get; } = [.. All(skeleton).Select(skeleton.GetBoneParent)];

        public Transform3D[] Rests { get; } = [.. All(skeleton).Select(skeleton.GetBoneRest)];

        /// <summary>The turn from the rest pose back to none.</summary>
        public Godot.Quaternion[] Back { get; } = [.. All(skeleton).Select(bone => skeleton.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion().Inverse())];

        public int Find(string name) => skeleton.FindBone(name);

        private static IEnumerable<int> All(Skeleton3D skeleton) => Enumerable.Range(0, skeleton.GetBoneCount());
    }
}
