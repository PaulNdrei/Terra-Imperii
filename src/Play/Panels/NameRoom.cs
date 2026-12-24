namespace Terra.Play.Panels;

/// <summary>Names in one row. A long name gives its end first, so a short one stays whole.</summary>
public static class NameRoom
{
    /// <summary>How long a name can be, so that all of them have room together. None gets less than `least`.</summary>
    public static float Longest(IEnumerable<float> widths, float room, float least)
    {
        var sorted = widths.Order().ToArray();
        for (var i = 0; i < sorted.Length; i++)
        {
            var share = room / (sorted.Length - i);
            if (sorted[i] > share)
            {
                return Math.Max(share, least);
            }
            room -= sorted[i];
        }
        return float.MaxValue;
    }
}
