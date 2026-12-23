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
}

/// <summary>The practice of a person in each kind of work, in ticks of work.</summary>
public sealed record Skills(int Woodcutting, int Quarrying, int Farming, int Milling, int Baking, int Building, int Fighting = 0)
{
    // About one day of work gives half of the best level.
    private const int HalfWay = 6_000;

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
        _ => this,
    };
}
