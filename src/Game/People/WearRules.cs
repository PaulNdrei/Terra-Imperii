using Terra.Play.Civilizations;

namespace Terra.Game.People;

/// <summary>Which parts go away because a person wears another part over them.</summary>
internal static class WearRules
{
    // What a helmet hides.
    private const Wear OnHead = Wear.Cropped | Wear.Curly | Wear.Bald | Wear.Bun | Wear.HighBun | Wear.Braid | Wear.Pigtails | Wear.Bob | Wear.Hat | Wear.Veil | Wear.Wig | Wear.LongWig | Wear.SideLock | Wear.HairCloth | Wear.Cap;

    // What has no place under armor or over it.
    private const Wear Wide = Wear.Apron | Wear.Shawl | Wear.Drape | Wear.Collar | Wear.Necklace | Wear.Fold;

    // A farmer puts the hat on over all other clothes, and these have no place below it.
    private const Wear BelowHat = Wear.Wig | Wear.LongWig | Wear.Cap;

    private const Wear Warm = Wear.Cloak | Wear.Shawl | Wear.Drape;

    /// <summary>
    /// In winter, a person with warm clothes wears a cloak or a wide cloth, and nobody else does. So the player sees who has
    /// none. `WARM` in <c>art/people/preview.py</c> has the same order.
    /// </summary>
    public static Wear InWinter(Look look, bool isWarm)
    {
        var best = (look.Clothes, look.Figure) switch
        {
            (Clothes.Greek, Figure.Woman or Figure.OldWoman) => Wear.Drape,
            (Clothes.Greek, Figure.Girl) or (Clothes.Punic, Figure.OldMan) or (_, Figure.Woman or Figure.OldWoman) => Wear.Shawl,
            _ => Wear.Cloak,
        };
        return (look.Wear & ~Warm) | (isWarm ? best : Wear.None);
    }

    /// <summary>What shows of the clothes. `options` are the parts that the model of the person has.</summary>
    public static Wear Shown(Wear wear, Wear[] options, bool isArmored)
    {
        if ((wear & Wear.Hat) != 0 && options.Contains(Wear.Hat))
        {
            wear &= ~BelowHat;
        }
        if (isArmored)
        {
            wear &= ~Wide;
            wear &= (wear & Wear.Helmet) != 0 ? ~OnHead : ~Wear.None;
        }
        return wear;
    }
}
