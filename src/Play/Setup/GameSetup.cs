using Terra.Play.Civilizations;
using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>
/// What the player chooses on the page of a new game. Each choice has a good value from the start, so the player can
/// begin at once.
/// </summary>
public sealed class GameSetup
{
    /// <summary>The land that nobody knows yet, in the choice "place".</summary>
    public const string NewLand = "new";
    public const string Place = "place";
    public const string People = "people";
    public const string Neighbor = "neighbor";
    public const string NeighborSkill = "skill";
    public const string NeighborTrait = "trait";
    public const string Map = "map";
    public const string Sight = "sight";

    private const string Surprise = "surprise";
    private const string Nobody = "none";
    private const string Known = "known";
    private const string Explore = "explore";
    private const string All = "all";
    private const string Fog = "fog";

    private readonly Dictionary<string, string> _chosen;

    /// <param name="offered">The civilizations that a player can choose.</param>
    /// <param name="last">The option of the last game for the name of a choice. A strange one gives the first option.</param>
    public GameSetup(IReadOnlyList<Civilization> offered, Func<string, string> last)
    {
        string[] names = [.. offered.Select(civilization => $"{civilization}")];
        string[] surprise = offered.Count > 1 ? [Surprise] : [];
        Civilization Of(string option, Civilization other) => option == Surprise ? other : Enum.Parse<Civilization>(option);

        // The order counts: the surprise of the neighbor is another civilization than the own one.
        Choices =
        [
            new(Place, SetupPart.Map, [NewLand, .. RealPlaces.Names], "place", (game, option, _) => game with { Place = option == NewLand ? "" : option }),
            new(People, SetupPart.City, [.. names, .. surprise], "civilization", (game, option, luck) =>
                game with { People = Of(option, offered[(int)(luck % (ulong)offered.Count)]) }),
            new(Neighbor, SetupPart.City, [.. surprise, .. names, Nobody], "civilization", (game, option, luck) =>
                game with { Neighbor = option == Nobody ? null : Of(option, CivilizationKinds.NeighborOf(game.People, offered, luck)) }),
            // The usual skill comes first, and an arrow to the left gives the easy one.
            new(NeighborSkill, SetupPart.City, [$"{RivalSkill.Normal}", $"{RivalSkill.Hard}", $"{RivalSkill.VeryHard}", $"{RivalSkill.Easy}"], "skill", (game, option, _) =>
                game with { NeighborSkill = Enum.Parse<RivalSkill>(option) }),
            new(NeighborTrait, SetupPart.More, [Surprise, .. Enum.GetValues<Trait>().Where(trait => trait != Trait.None).Select(trait => $"{trait}")], "trait", (game, option, _) =>
                game with { NeighborTrait = option == Surprise ? Trait.None : Enum.Parse<Trait>(option) }),
            new(Map, SetupPart.More, [Known, Explore], "setup.map", (game, option, _) => game with { Vision = game.Vision with { IsMapKnown = option == Known } }),
            // The fog becomes the first option when the computer players follow it too (#163).
            new(Sight, SetupPart.More, [All, Fog], "setup.sight", (game, option, _) => game with { Vision = game.Vision with { HasFog = option == Fog } }),
        ];
        _chosen = Choices.ToDictionary(choice => choice.Key, choice => last(choice.Key) is var option && choice.Options.Contains(option) ? option : choice.Options[0]);
    }

    public IReadOnlyList<SetupChoice> Choices { get; }

    /// <summary>The option of a choice.</summary>
    public string this[string key]
    {
        get => _chosen[key];
        set => _chosen[key] = Choices.Single(choice => choice.Key == key).Options.Contains(value)
            ? value
            : throw new ArgumentException($"The choice {key} has no {value}.", nameof(value));
    }

    /// <summary>
    /// What the next game should remember of a choice. The first option is no memory, so when another option becomes the
    /// first one, a player who never chose gets it too.
    /// </summary>
    public string MemoryOf(SetupChoice choice) => this[choice.Key] is var option && option == choice.Options[0] ? "" : option;

    /// <summary>The option some places after the one of this moment. After the last one comes the first one.</summary>
    public void Turn(SetupChoice choice, int step)
    {
        var at = choice.Options.ToList().IndexOf(this[choice.Key]) + step;
        this[choice.Key] = choice.Options[((at % choice.Options.Count) + choice.Options.Count) % choice.Options.Count];
    }

    /// <summary>The choices for the rules.</summary>
    /// <param name="number">The number of a new land. It also decides what is left to the surprise there.</param>
    /// <param name="luck">Decides it on a real place, which has no number.</param>
    public GameChoices Choose(ulong number, ulong luck)
    {
        var isNew = this[Place] == NewLand;
        return Choices.Aggregate(GameChoices.Land(isNew ? number : 0), (game, choice) => choice.Fill(game, this[choice.Key], isNew ? number : luck));
    }

    /// <summary>The name of the option of this moment.</summary>
    public string NameOf(SetupChoice choice, Texts texts) =>
        texts[Own(choice) is var own && texts.Has(own) ? own : $"{choice.Words}.{this[choice.Key]}"];

    /// <summary>One sentence about the option of this moment.</summary>
    public string HelpOf(SetupChoice choice, Texts texts) =>
        texts[((string[])[$"{Own(choice)}.help", $"{choice.Words}.{this[choice.Key]}.help"]).FirstOrDefault(texts.Has) ?? $"setup.{choice.Key}.help"];

    private string Own(SetupChoice choice) => $"setup.{choice.Key}.{this[choice.Key]}";
}
