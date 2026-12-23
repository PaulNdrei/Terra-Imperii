namespace Terra.Sim.Citizens;

public enum Skill : byte
{
    None,
    Woodcutting,
    Quarrying,
    Farming,
    Milling,
    Baking,
    Building,
    Fighting,
    Herding,
    Weaving,
}

/// <summary>The practice of a person in each kind of work, in ticks of work.</summary>
public sealed record Skills(int Woodcutting, int Quarrying, int Farming, int Milling, int Baking, int Building, int Fighting = 0, int Herding = 0, int Weaving = 0)
{
    // About one day of work gives half of the best level.
    private const int HalfWay = 6_000;

    // The text of the state hash. It names the new trades only when somebody knows them, so a city with no sheep has the
    // same hash as before them.
    public override string ToString() =>
        $"Skills {{ Woodcutting = {Woodcutting}, Quarrying = {Quarrying}, Farming = {Farming}, Milling = {Milling}, Baking = {Baking}, Building = {Building}, Fighting = {Fighting}"
        + $"{(Herding + Weaving == 0 ? "" : $", Herding = {Herding}, Weaving = {Weaving}")} }}";

    public static Skills None { get; } = new(0, 0, 0, 0, 0, 0);

    /// <summary>From 0 to 999. It grows fast at first and then slowly. A master works twice as fast.</summary>
    public int Level(Skill skill)
    {
        long practice = Practice(skill);
        return (int)(practice * 1000 / (practice + HalfWay));
    }

    public int Practice(Skill skill) => skill switch
    {
        Skill.Woodcutting => Woodcutting,
        Skill.Quarrying => Quarrying,
        Skill.Farming => Farming,
        Skill.Milling => Milling,
        Skill.Baking => Baking,
        Skill.Building => Building,
        Skill.Fighting => Fighting,
        Skill.Herding => Herding,
        Skill.Weaving => Weaving,
        _ => 0,
    };

    public Skills After(Skill skill, int ticks) => skill switch
    {
        Skill.Woodcutting => this with { Woodcutting = Woodcutting + ticks },
        Skill.Quarrying => this with { Quarrying = Quarrying + ticks },
        Skill.Farming => this with { Farming = Farming + ticks },
        Skill.Milling => this with { Milling = Milling + ticks },
        Skill.Baking => this with { Baking = Baking + ticks },
        Skill.Building => this with { Building = Building + ticks },
        Skill.Fighting => this with { Fighting = Fighting + ticks },
        Skill.Herding => this with { Herding = Herding + ticks },
        Skill.Weaving => this with { Weaving = Weaving + ticks },
        _ => this,
    };
}
