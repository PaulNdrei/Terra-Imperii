using System.Globalization;
using Godot;
using Terra.Play.Motion;

namespace Terra.Game.Motion;

/// <summary>One flicker or jump.</summary>
/// <param name="Kind">"flicker" or "jump".</param>
/// <param name="Thing">What is there, such as "tree".</param>
/// <param name="Place">The place in the world, in metres.</param>
/// <param name="Far">The distance from the camera, in metres.</param>
/// <param name="Picture">The number of the picture in the trip.</param>
/// <param name="Patch">The place in the picture.</param>
internal sealed record Finding(string Kind, string Thing, Vector3 Place, float Far, int Picture, Patch Patch)
{
    private static readonly float[] Bands = [15, 30, 60, 120, 250, 500, float.MaxValue];

    /// <summary>Things of one kind at almost the same distance have one cause, so they are one line of the table.</summary>
    public (string Kind, string Thing, int Band) Group => (Kind, Thing, Array.FindIndex(Bands, end => Far < end));
}

/// <summary>Counts all findings, and keeps the pictures of only the worst ones of each group.</summary>
internal sealed class Findings(string folder)
{
    private const int StripsForGroup = 2;
    private const int MostStrips = 16;
    private readonly Dictionary<(string, string, int), List<(Finding Finding, Image? Strip)>> _groups = [];

    public void Add(Finding finding, Func<Image> strip)
    {
        if (!_groups.TryGetValue(finding.Group, out var group))
        {
            _groups[finding.Group] = group = [];
        }
        var kept = group.Where(item => item.Strip is not null).ToList();
        var isWorse = kept.Count < StripsForGroup || kept.Any(item => item.Finding.Patch.Strength < finding.Patch.Strength);
        if (isWorse && kept.Count == StripsForGroup)
        {
            var least = group.IndexOf(kept.MinBy(item => item.Finding.Patch.Strength));
            group[least].Strip!.Dispose();
            group[least] = (group[least].Finding, null);
        }
        group.Add((finding, isWorse ? strip() : null));
    }

    /// <summary>Saves the strips and prints the table.</summary>
    public void Report(string trip, int pictures)
    {
        var count = _groups.Values.Sum(group => group.Count);
        List<string> lines = [string.Create(CultureInfo.InvariantCulture, $"{trip}: {pictures} pictures, {count} findings.")];
        if (count > 0)
        {
            lines.Add("strength  count  kind     thing            distance    place (x, z)   picture  strip");
        }
        var number = 0;
        var order = _groups.Values.OrderByDescending(group => group.Max(item => item.Finding.Patch.Strength)).ToList();
        foreach (var group in order)
        {
            var (worst, _) = group.MaxBy(item => item.Finding.Patch.Strength);
            List<string> names = [];
            foreach (var (finding, strip) in group.Where(item => item.Strip is not null).OrderByDescending(item => item.Finding.Patch.Strength))
            {
                if (number < MostStrips)
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{++number:00}-{finding.Kind}-{finding.Thing}-{finding.Far:0}m.png");
                    strip!.SavePng(Path.Combine(folder, name));
                    names.Add(name);
                }
                strip!.Dispose();
            }
            var far = string.Create(CultureInfo.InvariantCulture, $"{group.Min(item => item.Finding.Far):0}-{group.Max(item => item.Finding.Far):0} m");
            var place = string.Create(CultureInfo.InvariantCulture, $"{worst.Place.X:0}, {worst.Place.Z:0}");
            lines.Add($"{worst.Patch.Strength,8:0}  {group.Count,5}  {worst.Kind,-8} {worst.Thing,-16} {far,-11} {place,-14} {worst.Picture,7}  {string.Join(" ", names)}");
        }
        File.WriteAllLines(Path.Combine(folder, "table.txt"), lines);
        foreach (var line in lines)
        {
            GD.Print($"MOTION {line}");
        }
    }
}
