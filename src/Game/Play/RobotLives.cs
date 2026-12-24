using Godot;
using Terra.Play.Cities;
using Terra.Play.Stories;

using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Lives;

namespace Terra.Game.Play;

/// <summary>What the robot does and asks about the story of one life.</summary>
internal sealed partial class Robot
{
    // Only the robot is so fast. It saves time in a test. The rules need all the power of the machine then, so the land and the
    // houses leave the picture for that time.
    private void Hurry(int speed)
    {
        play.Clock.Speed = speed;
        GetViewport().Disable3D = speed >= 40;
    }

    // `repeat 15 shift-click place:Hut:10,20` does one step so many times, and `pass 10000` waits for so many ticks of the rules.
    private async Task<bool> DoLife(string[] words)
    {
        switch (words[0])
        {
            case "repeat":
                for (var i = 0; i < Number(words[1]); i++)
                {
                    await Do(words[2..]);
                }
                return true;
            case "pass":
                for (var end = play.World.Now + (long)Number(words[1]); play.World.Now < end;)
                {
                    await Frames(2);
                }
                return true;
            default:
                return false;
        }
    }

    // `newborn` (the youngest one with no mark), `told` (a person with a mark and a whole story, from the birth to the first
    // child) and `grave` (the newest one). A click finds each of them.
    private Vector2? LifePlace(string what)
    {
        var world = play.World;
        var found = what switch
        {
            "newborn" => world.Ours<Citizen>().Where(item => Body.Age(item.Component, world.Now) < 1 && !world.Has<Followed>(item.Entity)).Select(item => item.Entity).LastOrDefault(CanClick),
            "told" => Told().FirstOrDefault(CanClick),
            "grave" => world.All<Grave>().Where(item => item.Component.IsLaid && world.Has<Position>(item.Entity)).Select(item => item.Entity).LastOrDefault(),
            _ => default,
        };
        return found.Id == 0 ? null : shown(found.Id) is { } drawn ? new(drawn.X, drawn.Z) : world.Get<Position>(found) is var at ? new(at.X / 1000f, at.Z / 1000f) : null;
    }

    // `meets:newborn` (this place exists), `told`, `followed:3` (so many people have the mark), `aged:15` (one of them has this age), and
    // `reads:Worked`: the open panel says this event of the selected life.
    private bool? Story(string[] parts, int number) => parts[0] switch
    {
        "meets" => LifePlace(parts[1]) is not null,
        "told" => Told().Any(),
        "followed" => play.World.Ours<Followed>().Count == number,
        "aged" => play.World.Ours<Followed>().Any(item => Body.Age(play.World.Get<Citizen>(item.Entity), play.World.Now) >= number),
        "reads" => play.Selection.Items is [var only] && Part("Story") is { } story
            && Said(only, parts[1]).ToList() is var said && story.GetChildren().OfType<Label>().Any(label => said.Contains(label.Text)),
        _ => null,
    };

    private IEnumerable<string> Said(int person, string what) => Terra.Sim.Lives.Life.Of(play.World, new(person)).Lines
        .Where(line => $"{line.Event}" == what).Select(line => StoryWords.Say(play.World, play.Texts, person, line));

    private IEnumerable<Entity> Told() => play.World.Ours<Followed>().Select(item => item.Entity).Where(person =>
        StoryWords.InBrief(play.World, play.Texts, person.Id) is var story
        && ((string[])["Born", "Worked", "Married", "HadChild"]).All(what => Said(person.Id, what).Any(story.Contains)));
}
