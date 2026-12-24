using Godot;
using Terra.Game.Land;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The crown of a near tree that is bare in winter loses its leaves in small parts. No part leaves its place.</summary>
public sealed class CrownTests
{
    [Theory]
    [InlineData(nameof(TreeShape.Oak), 0)]
    [InlineData(nameof(TreeShape.Oak), 1)]
    [InlineData(nameof(TreeShape.Ash), 0)]
    [InlineData(nameof(TreeShape.Ash), 1)]
    public void Each_part_of_the_crown_goes_away_at_its_own_place(string shape, int detail)
    {
        var crown = TreeMeshes.Shape(Enum.Parse<TreeShape>(shape), detail);
        List<float> moments = [];
        for (var i = 0; i < crown.Faces.Count; i += 3)
        {
            int[] face = [crown.Faces[i], crown.Faces[i + 1], crown.Faces[i + 2]];
            if (crown.Colors[face[0]].A < 0.5f)
            {
                continue;
            }
            var (place, moment) = crown.Ends[face[0]];
            Assert.All(face, point => Assert.Equal((place, moment), crown.Ends[point]));
            Assert.All(face, point => Assert.InRange(crown.Points[point].DistanceTo(place), 0, 1.6f));
            Assert.InRange(moment, 0, 1);
            moments.Add(moment);
        }

        // Some parts go away in each fifth of the time, and never most of them.
        for (var fifth = 0; fifth < 5; fifth++)
        {
            var part = moments.Count(moment => moment >= fifth / 5f && moment < (fifth + 1) / 5f) / (float)moments.Count;
            Assert.InRange(part, 0.05f, 0.4f);
        }
    }

    [Theory]
    [InlineData(nameof(TreeShape.Oak))]
    [InlineData(nameof(TreeShape.Ash))]
    public void The_large_faces_go_in_clumps_and_not_as_single_triangles(string shape)
    {
        // Detail 1 has fewer small leaves. A small leaf has five points with one end, and a large face has three.
        var faces = TreeMeshes.Shape(Enum.Parse<TreeShape>(shape), 1).Ends.Where(end => end != default)
            .GroupBy(end => end).Where(part => part.Count() == 3).Select(part => part.Key).ToList();
        var pairs = from a in faces from b in faces where a != b select (Far: a.Place.DistanceTo(b.Place), Apart: Math.Abs(a.Moment - b.Moment));
        var all = pairs.ToList();

        Assert.True(all.Where(pair => pair.Far < 0.8f).Average(pair => pair.Apart) < all.Average(pair => pair.Apart) * 0.7f);
    }

    [Fact]
    public void A_far_tree_and_a_green_tree_share_the_points_of_their_faces()
    {
        Assert.True(TreeMeshes.Shape(TreeShape.Oak, 0).Points.Count > TreeMeshes.Shape(TreeShape.Oak, 2).Points.Count);
        Assert.All(TreeMeshes.Shape(TreeShape.Oak, 2).Ends, end => Assert.Equal(default, end));
        Assert.All(TreeMeshes.Shape(TreeShape.Olive, 0).Ends, end => Assert.Equal(default, end));
    }
}
