namespace Terra.Play.Maps.Drawing;

/// <summary>The hand that draws a map. <see cref="MapLook"/> has the values of each one, and each people names its own.</summary>
public enum MapStyle : byte
{
    /// <summary>Strong paint on papyrus: a deep sea with small waves, and a red meander.</summary>
    Atlas,

    /// <summary>Thin paint on papyrus: lines of ink follow the coast far into a pale sea, and a running wave goes around.</summary>
    Papyrus,

    /// <summary>Brown ink on parchment with only a breath of color, and a scale around it. No people uses it yet: it waits for the map of the explored land (#278).</summary>
    Ink,
}
