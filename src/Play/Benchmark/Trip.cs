namespace Terra.Play.Benchmark;

/// <summary>What the camera sees at one moment of the trip.</summary>
/// <param name="X">The place in the middle, in metres to the east of the first village.</param>
/// <param name="Z">The same, to the south.</param>
/// <param name="Zoom">The distance to that place, in metres.</param>
/// <param name="Turn">In degrees.</param>
/// <param name="Tilt">In degrees. 0 looks to the horizon.</param>
/// <param name="Hour">The hour of the light. After midnight it goes on with 25.</param>
/// <param name="Year">0 is the first day of spring, and 0.8 is winter.</param>
public readonly record struct TripPose(double X, double Z, double Zoom, double Turn, double Tilt, double Hour, double Year);

/// <summary>One part of the trip. The result has numbers for each.</summary>
public sealed record TripPart(string Name, double From);

/// <summary>
/// The camera trip of the benchmark. It is the same each time, so two results are comparable, and it is also the trailer.
/// A change of the trip makes the old numbers useless.
/// </summary>
public static class Trip
{
    /// <summary>The town of the trip, for the same rules as in a normal game.</summary>
    public const ulong Map = 12;
    public const int People = 100;
    public const int SecondsBefore = 90;

    /// <summary>With a lower camera, each roof stays closed.</summary>
    public const double LeastTiltToOpen = 24;

    private static readonly (double At, TripPose Pose)[] Keys =
    [
        (0, new(-70, -18, 72, 312, 11, 5.4, 0.1)),
        (6, new(-46, -39, 60, 316, 13, 6.3, 0.1)),
        (11, new(-14, -14, 42, 292, 18, 8, 0.11)),
        (16, new(-9, 3.6, 13, 274, 8, 10, 0.12)),
        (20.5, new(2, 2, 11, 277, 7, 11.7, 0.13)),
        (24, new(25, -4, 27, 300, 19, 13, 0.135)),
        (27.5, new(50, -8, 20, 330, 20, 14.5, 0.14)),
        (32.5, new(6, -36.5, 13, 380, 46, 17, 0.15)),
        (35.5, new(5.5, -36.5, 12.5, 386, 43, 17.8, 0.15)),
        (41, new(-4, -8, 62, 398, 15, 19.7, 0.2)),
        (46, new(0, 4, 40, 410, 14, 21.6, 0.36)),
        (50.5, new(-2, 2, 42, 420, 14, 28, 0.76)),
        (54, new(-6, -4, 62, 434, 15, 31, 0.86)),
        (58, new(-12, -12, 100, 446, 17, 32.6, 0.88)),
    ];

    private static readonly double[] Times = [.. Keys.Select(key => key.At)];
    private static readonly SmoothCurve X = Curve(pose => pose.X);
    private static readonly SmoothCurve Z = Curve(pose => pose.Z);
    private static readonly SmoothCurve Zoom = Curve(pose => Math.Log(pose.Zoom));
    private static readonly SmoothCurve Turn = Curve(pose => pose.Turn);
    private static readonly SmoothCurve Tilt = Curve(pose => pose.Tilt);
    private static readonly SmoothCurve Hour = Curve(pose => pose.Hour);
    private static readonly SmoothCurve Year = Curve(pose => pose.Year);

    public static IReadOnlyList<TripPart> Parts { get; } =
    [
        new("dawn", 0), new("street", 11), new("work", 23), new("inside", 30), new("dusk", 36.5), new("night", 43), new("winter", 52.5),
    ];

    public static double Seconds => Keys[^1].At;

    public static TripPose At(double time) =>
        new(X.At(time), Z.At(time), Math.Exp(Zoom.At(time)), Turn.At(time), Tilt.At(time), Hour.At(time), Year.At(time));

    /// <summary>The number of the part.</summary>
    public static int PartAt(double time) => Math.Max(0, Parts.Count(part => part.From <= time) - 1);

    /// <summary>
    /// The keys that leave the trip and close its result. Alt+Tab, a picture of the screen and the sound keys must not.
    /// </summary>
    /// <param name="key">The name that Godot gives to the key.</param>
    /// <param name="isWithAnother">Alt, Ctrl or the Windows key is down too.</param>
    public static bool IsEndedBy(string key, bool isWithAnother) => !isWithAnother && key is ("Escape" or "Enter" or "KpEnter" or "Space");

    private static SmoothCurve Curve(Func<TripPose, double> value) => new(Times, [.. Keys.Select(key => value(key.Pose))]);
}
