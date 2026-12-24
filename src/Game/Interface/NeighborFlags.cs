using Godot;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The part of the top bar for the other cities: a flag for each one that we know, with a face that tells how it is
/// between us. The flags are the ones of their houses, so the player knows whom each one means.
/// </summary>
internal sealed partial class NeighborFlags : MarblePlate
{
    private const float FlagSize = 31;
    private readonly PlayState _play;
    private readonly List<(SlotButton Flag, Glyph Face)> _signs = [];
    private Label? _name;
    private string _shape = "";

    public NeighborFlags(PlayState play)
        : base(false, 5, 5)
    {
        _play = play;
        Visible = false;
    }

    public NeighborFlags()
        : this(null!)
    {
    }

    /// <summary>The bar has little room, so the name of the only neighbor goes away.</summary>
    public bool IsNarrow
    {
        get;
        set
        {
            field = value;
            _name?.Visible = !value;
        }
    }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var cities = _play.Neighbors;
        Visible = cities.Count > 0;
        var shape = string.Join(' ', cities);
        if (shape != _shape)
        {
            _shape = shape;
            Build(cities);
        }
        foreach (var (city, sign) in cities.Zip(_signs))
        {
            var level = RelationWords.LevelOf(_play.World, city);
            (sign.Face.Sign, sign.Face.Color) = (Style.FaceOf(level), Style.Of(level));
            sign.Flag.IsActive = _play.IsRelationOpen && _play.Neighbor == city;
        }
    }

    private void Build(IReadOnlyList<int> cities)
    {
        Style.Clear(this);
        _signs.Clear();
        _name = null;
        var row = Style.Row(cities.Count == 1 ? 5 : 7);
        foreach (var (place, city) in cities.Index())
        {
            var flag = new SlotButton(FlagSize, "", () => _play.ToggleRelation(city), flag: CityFlag.Of(_play.World, city)) { Name = place == 0 ? "Neighbors" : $"Neighbors{place + 1}", Tip = () => TipOf(city) };
            flag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var face = new Glyph(Sign.Calm, cities.Count == 1 ? 20 : 17);
            _signs.Add((flag, face));
            var state = Style.Row(5, face);
            if (cities.Count == 1)
            {
                _name = Style.Text(RelationWords.Name(_play.World, city), 16);
                _name.Visible = !IsNarrow;
                state.AddChild(_name);
                state.MoveChild(_name, 0);
            }
            row.AddChild(Style.Row(cities.Count == 1 ? 5 : 2, flag, TipLayer.For(state, () => TipOf(city))));
        }
        AddChild(row);
    }

    private Tip TipOf(int city) =>
        new(RelationWords.Name(_play.World, city), RelationWords.Summary(_play.World, Texts, city), Texts["page.help"], Key: Texts.KeyOf(KeyActions.Neighbors));
}
