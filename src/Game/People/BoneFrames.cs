using Godot;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Reads the frames of an animation into plain numbers. The people and the animals use it.</summary>
/// <param name="skeleton">The skeleton of the file.</param>
/// <param name="order">The number of our bone for each bone of the engine, or -1.</param>
/// <param name="count">How many bones we have.</param>
/// <param name="movable">The numbers of the bones that also have a place.</param>
internal sealed class BoneFrames(Skeleton3D skeleton, int[] order, int count, int[] movable)
{
    private const float FramesPerSecond = 30;

    // A question to the engine is slow, so each one happens once.
    private readonly int[] _parents = [.. All(skeleton).Select(skeleton.GetBoneParent)];
    private readonly Transform3D[] _rests = [.. All(skeleton).Select(skeleton.GetBoneRest)];

    // The turn from the rest pose back to none.
    private readonly Godot.Quaternion[] _back = [.. All(skeleton).Select(bone => skeleton.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion().Inverse())];

    public static int CountOf(Animation animation) => Mathf.RoundToInt(animation.Length * FramesPerSecond) + 1;

    /// <summary>`turns` gets the turn of each bone from its parent, and `places` the places of the movable bones, for each frame.</summary>
    public void Read(Animation animation, Quaternion[] turns, Vector3[] places)
    {
        var tracks = Enumerable.Range(0, animation.GetTrackCount())
            .Select(track => new Track(track, skeleton.FindBone(animation.TrackGetPath(track).GetConcatenatedSubNames()), animation.TrackGetType(track)))
            .ToArray();
        for (var frame = 0; frame < CountOf(animation); frame++)
        {
            ReadFrame(animation, tracks, frame, turns.AsSpan(frame * count, count), places.AsSpan(frame * movable.Length, movable.Length));
        }
    }

    private static IEnumerable<int> All(Skeleton3D skeleton) => Enumerable.Range(0, skeleton.GetBoneCount());

    // The file has the turns of the engine. The rig wants the difference with the rest pose, in the space of the body.
    private void ReadFrame(Animation animation, Track[] tracks, int frame, Span<Quaternion> ours, Span<Vector3> places)
    {
        var time = Math.Min(frame / FramesPerSecond, animation.Length);
        var poses = (Transform3D[])_rests.Clone();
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
            var parent = _parents[bone];
            if (parent >= 0)
            {
                poses[bone] = poses[parent] * poses[bone];
            }
            turns[bone] = (poses[bone].Basis.GetRotationQuaternion() * _back[bone]).Normalized();
            var number = order[bone];
            if (number < 0)
            {
                continue;
            }
            var above = parent < 0 ? Godot.Quaternion.Identity : turns[parent].Inverse();
            var own = (above * turns[bone]).Normalized();
            ours[number] = new Quaternion(own.X, own.Y, own.Z, own.W);
            var place = Array.IndexOf(movable, number);
            if (place >= 0)
            {
                var from = parent < 0 ? Godot.Vector3.Zero : poses[parent].Origin;
                var at = above * (poses[bone].Origin - from);
                places[place] = new Vector3(at.X, at.Y, at.Z);
            }
        }
    }

    private readonly record struct Track(int Number, int Bone, Animation.TrackType Type);
}
