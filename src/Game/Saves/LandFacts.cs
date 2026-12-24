using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>What a player wants to know about a land before the start. <see cref="LandFact"/> measures it.</summary>
internal sealed partial class LandFacts : GridContainer
{
    private const float Line = 26;
    private readonly Texts _texts = null!;
    private readonly float _width;
    private IReadOnlyList<LandFact> _shown = [];

    public LandFacts()
    {
    }

    public LandFacts(Texts texts, float width)
    {
        (_texts, _width) = (texts, width);
        Style.Quiet(this);
        Columns = 2;

        // The room is there before the land is ready, so nothing moves.
        CustomMinimumSize = new(width, 2 * Line);
        AddThemeConstantOverride("h_separation", 8);
        AddThemeConstantOverride("v_separation", 0);
    }

    /// <summary>Shows the facts, or nothing while nobody knows them.</summary>
    public void Show(IReadOnlyList<LandFact> facts)
    {
        if (facts.SequenceEqual(_shown))
        {
            return;
        }
        _shown = facts;
        Style.Clear(this);
        foreach (var fact in facts)
        {
            var words = Style.Row(9, new Glyph(SignOf(fact.Topic), 20, Style.Accent), Style.Text(_texts[fact.Words], Style.Body));
            words.CustomMinimumSize = new((_width - 8) / 2, Line);
            AddChild(words);
        }
    }

    private static Sign SignOf(LandTopic topic) => topic switch
    {
        LandTopic.Fields => Sign.Fields,
        LandTopic.Woods => Sign.Woods,
        LandTopic.River => Sign.Water,
        _ => Sign.Rock,
    };
}
