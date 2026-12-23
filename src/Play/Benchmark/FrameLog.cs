using System.Text.Json;
using System.Text.Json.Serialization;
using Terra.Play.Pictures;

namespace Terra.Play.Benchmark;

/// <summary>How well the game goes, in one word for the player.</summary>
public enum Pace
{
    Great,

    /// <summary>The goal: 30 pictures in a second.</summary>
    Good,

    /// <summary>It works, but it is not fluid.</summary>
    Tight,

    /// <summary>Under the minimum of 15.</summary>
    Slow,
}

/// <summary>One picture of the trip. All times are seconds.</summary>
/// <param name="At">The time in the trip.</param>
/// <param name="Part">The number of the part.</param>
/// <param name="Length">The time from the last picture to this one.</param>
/// <param name="Cpu">The work of the processor to draw it.</param>
/// <param name="Gpu">The work of the graphics card.</param>
/// <param name="Triangles">The number of triangles, with the shadows.</param>
/// <param name="DrawCalls">The number of orders to the card.</param>
/// <param name="Memory">The memory of the whole program, in MB.</param>
public readonly record struct Frame(double At, int Part, double Length, double Cpu, double Gpu, long Triangles, int DrawCalls, double Memory = 0);

public sealed record PartResult(string Name, double Fps, double Slowest1, double CpuMs, double GpuMs, long Triangles, int DrawCalls, double MemoryMb);

/// <summary>The slowest half second.</summary>
public sealed record SlowMoment(double At, string Part, double Fps);

/// <summary>Another program that worked hard, with the number of processor cores that it used.</summary>
public sealed record OtherProgram(string Name, double Cores);

public sealed record TripResult(
    double Fps, double Slowest1, double RulesMs, double SlowestRulesMs, SlowMoment Moment, IReadOnlyList<PartResult> Parts, IReadOnlyList<OtherProgram> DisturbedBy)
{
    private static readonly JsonSerializerOptions Style = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(), new Rounded() },
    };

    public Pace Pace => FrameLog.PaceOf(Fps, Slowest1);

    /// <summary>The computer and the size of the picture. Two results are comparable only when these are equal, and the quality too.</summary>
    public string Computer { get; init; } = "";

    public string Size { get; init; } = "";

    public Quality Quality { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, Style);

    private sealed class Rounded : JsonConverter<double>
    {
        public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetDouble();

        public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options) => writer.WriteNumberValue(Math.Round(value, 2));
    }
}

/// <summary>Collects the pictures of the trip, and makes the numbers.</summary>
public sealed class FrameLog
{
    private const double MomentSeconds = 0.5;

    private readonly List<Frame> _frames = [];

    public void Add(Frame frame) => _frames.Add(frame);

    /// <summary>The player reads a whole number and "30 or more runs well", so the word must agree with that number.</summary>
    public static Pace PaceOf(double fps, double slowest1) => Math.Round(fps, MidpointRounding.AwayFromZero) switch
    {
        < 15 => Pace.Slow,
        < 30 => Pace.Tight,
        >= 50 when slowest1 >= 30 => Pace.Great,
        _ => Pace.Good,
    };

    /// <summary>The quality to try after a result that is too slow, or null.</summary>
    public static Quality? LowerFor(double fps, Quality quality) =>
        PaceOf(fps, fps) is Pace.Tight or Pace.Slow && quality < Quality.Low ? quality + 1 : null;

    /// <param name="rules">The seconds of each tick of the rules.</param>
    /// <param name="others">The programs that disturbed the trip.</param>
    public TripResult Finish(IReadOnlyList<double> rules, IReadOnlyList<OtherProgram> others)
    {
        var parts = _frames.GroupBy(frame => frame.Part).OrderBy(part => part.Key).Select(part => new PartResult(
            Trip.Parts[part.Key].Name,
            Fps(part),
            Slowest1([.. part]),
            part.Average(frame => frame.Cpu) * 1000,
            part.Average(frame => frame.Gpu) * 1000,
            (long)part.Average(frame => frame.Triangles),
            (int)part.Average(frame => frame.DrawCalls),
            part.Max(frame => frame.Memory)));
        return new(
            Fps(_frames),
            Slowest1(_frames),
            rules.DefaultIfEmpty().Average() * 1000,
            rules.DefaultIfEmpty().Max() * 1000,
            Slowest(),
            [.. parts],
            others);
    }

    private static double Fps(IEnumerable<Frame> frames) => 1 / frames.Average(frame => frame.Length);

    private static double Slowest1(List<Frame> frames) =>
        1 / frames.Select(frame => frame.Length).OrderDescending().Take(Math.Max(1, frames.Count / 100)).Average();

    private SlowMoment Slowest()
    {
        var (worst, at, first, length) = (double.MaxValue, 0, 0, 0.0);
        for (var i = 0; i < _frames.Count; i++)
        {
            length += _frames[i].Length;
            for (; length - _frames[first].Length >= MomentSeconds; first++)
            {
                length -= _frames[first].Length;
            }
            if (length >= MomentSeconds && (i - first + 1) / length < worst)
            {
                (worst, at) = ((i - first + 1) / length, (first + i) / 2);
            }
        }
        return worst < double.MaxValue ? new(_frames[at].At, Trip.Parts[_frames[at].Part].Name, worst) : new(0, Trip.Parts[0].Name, Fps(_frames));
    }
}
