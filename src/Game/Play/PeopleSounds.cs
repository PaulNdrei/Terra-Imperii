using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Hearing;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Play;

/// <summary>
/// The sounds of the people: each hit, cut and step at the moment when the picture shows it. At a higher speed it plays
/// fewer of them, and never faster ones.
/// </summary>
internal sealed class PeopleSounds(GameClock clock, LandView land)
{
    // The load is on the ground at this part of the movement, or in the hands.
    private const float Down = 0.48f;
    private const float Up = 0.42f;

    // A person who was already at the end when the picture began makes no late sound.
    private const float TooLate = 0.9f;
    private const float SoftLift = -6;
    private const float SoftWater = -8;

    // The part of the work at the well: the bucket goes down first, and the jar fills at the end.
    private static readonly Beat BucketFalls = new(0.06f);
    private static readonly Beat JarFills = new(0.8f);

    private readonly Dictionary<int, Heard> _people = [];

    /// <summary>A person worked from one picture to the next one.</summary>
    public void Work(Entity person, Move motion, double before, double now, Vector3 place)
    {
        var world = clock.Shown;
        if (clock.IsPaused || !world.TryGet<Doing>(person, out var doing))
        {
            return;
        }
        var heard = Of(person.Id);
        if (doing.Act.Deed is Deed.Take or Deed.Put or Deed.Drink or Deed.Kindle)
        {
            Touch(doing, heard, place);
            return;
        }
        var length = Swing.Cycle(motion);
        foreach (var cue in length > 0 ? WorkSounds.Strokes(doing.Act.Deed) : [])
        {
            if (cue.Beat.Falls(before / length, now / length, length, clock.Speed) && heard.Strokes.Next(clock.Speed))
            {
                Sounds.PlayAt(cue.Sound, place);
            }
        }
        if (doing.Act.Deed == Deed.DrawWater)
        {
            Draw(new(doing.Act.Target), heard, place);
        }
    }

    /// <summary>A foot of a person meets the ground.</summary>
    public void Step(int person, Vector3 place)
    {
        // Most people are too far, so the ground of their steps does not matter.
        if (clock.IsPaused || !Sounds.IsHeard(Sound.Footstep, place) || !Of(person).Steps.Next(clock.Speed))
        {
            return;
        }
        var at = new Position((int)(place.X * 1000), (int)(place.Z * 1000));
        var ground = Footings.Of(clock.Shown, at, land.Winter(), land.DepthAt(place.X, place.Z));
        Sounds.PlayAt(WorkSounds.Of(ground), place, ground == Footing.Water ? SoftWater : 0);
    }

    // One sound for each load, at the moment when it meets the ground or leaves it.
    private void Touch(Doing doing, Heard heard, Vector3 place)
    {
        var deed = doing.Act.Deed;
        var share = (clock.Shown.Now - 1 + clock.Blend - doing.Since) / Math.Max(1, doing.Until - doing.Since);
        if (heard.Touched == doing.Since || share < (deed is Deed.Put or Deed.Kindle ? Down : Up))
        {
            return;
        }
        heard.Touched = doing.Since;
        var sound = deed switch
        {
            Deed.Drink => Sound.SmallSplash,
            Deed.Kindle => Sound.LogDown,
            _ => WorkSounds.Of(doing.Act.Good),
        };
        if (sound is not null && share < TooLate && heard.Loads.Next(clock.Speed))
        {
            Sounds.PlayAt(sound, place, deed switch { Deed.Drink => SoftWater, Deed.Put => 0, _ => SoftLift });
        }
    }

    private void Draw(Entity well, Heard heard, Vector3 place)
    {
        var world = clock.Shown;
        if (!world.TryGet<Building>(well, out var building) || building.Kind.Recipe is not { } recipe)
        {
            return;
        }
        var share = world.TryGet<WorkDone>(well, out var work) ? (double)work.Amount / recipe.Work : 0;
        var before = share < heard.Drawn ? 0 : heard.Drawn;
        heard.Drawn = share;
        foreach (var (beat, sound) in ((Beat, Sound)[])[(BucketFalls, Sound.Bucket), (JarFills, Sound.JarFills)])
        {
            if (beat.Falls(before, share))
            {
                Sounds.PlayAt(sound, place);
            }
        }
    }

    private Heard Of(int person) => _people.TryGetValue(person, out var heard) ? heard : _people[person] = new();

    /// <summary>What the ear already got from a person.</summary>
    private sealed class Heard
    {
        public Rhythm Strokes { get; } = new();

        public Rhythm Steps { get; } = new();

        public Rhythm Loads { get; } = new();

        /// <summary>The start of the last load that sounded.</summary>
        public long Touched { get; set; } = -1;

        /// <summary>The part of the water that was up at the last picture.</summary>
        public double Drawn { get; set; }
    }
}
