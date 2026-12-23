namespace Terra.Game.Audio;

/// <summary>
/// One sound of the game. The files are `Sounds/name.ogg`, or `name-1.ogg`, `name-2.ogg` and so on for a
/// sound with variations. `Reach` is the distance in meters at which nobody hears it.
/// </summary>
public sealed record Sound(string Name, string Bus = AudioBuses.Sounds, float Reach = 160, bool Loop = false)
{
    public static readonly Sound HornGoodNews = new("horn-good-news");
    public static readonly Sound HornWarning = new("horn-warning");
    public static readonly Sound Achievement = new("achievement");
    public static readonly Sound BuildingPlaced = new("building-placed");
    public static readonly Sound BuildingReady = new("building-ready", Reach: 300);

    public static readonly Sound Axe = new("axe");
    public static readonly Sound FallingTree = new("falling-tree", Reach: 250);
    public static readonly Sound Pick = new("pick");
    public static readonly Sound Hammer = new("hammer");
    public static readonly Sound Footstep = new("footstep", Reach: 45);

    public static readonly Sound WindInTrees = new("wind-in-trees", AudioBuses.Nature, 140, Loop: true);
    public static readonly Sound River = new("river", AudioBuses.Nature, 120, Loop: true);
    public static readonly Sound Blackbird = new("blackbird", AudioBuses.Nature);
    public static readonly Sound Sparrow = new("sparrow", AudioBuses.Nature, 90);
    public static readonly Sound Dove = new("dove", AudioBuses.Nature);
    public static readonly Sound Owl = new("owl", AudioBuses.Nature);
    public static readonly Sound Gull = new("gull", AudioBuses.Nature, 200);
    public static readonly Sound Wings = new("wings", AudioBuses.Nature, 90);
    public static readonly Sound Splash = new("splash", AudioBuses.Nature, 220);
    public static readonly Sound SmallSplash = new("small-splash", AudioBuses.Nature, 80);
    public static readonly Sound Sea = new("sea", AudioBuses.Nature, 170, Loop: true);
    public static readonly Sound Crickets = new("crickets", AudioBuses.Nature, 110, Loop: true);
}
