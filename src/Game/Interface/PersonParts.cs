using Godot;
using Terra.Game.People;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>The three parts below a person: what they carry, where they work, and their home with the family.</summary>
internal sealed partial class SelectionPanel
{
    private const float LoadWide = 122;
    private const float WorkWide = 158;
    private const float KinWide = 60;
    private const int Slot = 42;
    private const int MostRelatives = 4;

    // Two places, also when one is empty: the load and the tool.
    private VBoxContainer Carries(int id)
    {
        var entity = new Entity(id);
        var slots = Style.Row(4);
        var text = Style.Paragraph("", LoadWide, Style.Body);
        var weight = Style.Text("", Style.Small, Style.SoftInk);
        var before = "";
        _live.Add(() =>
        {
            if (!World.TryGet<Hands>(entity, out var hands) || !World.TryGet<Citizen>(entity, out var citizen))
            {
                return;
            }
            var cart = Carriers.Led(World, entity);
            var most = Body.MostWeight(citizen, World.Now);
            var now = $"{hands}|{cart}|{most}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(slots);
            var load = cart is not null ? PersonWords.Hands(World, Texts, id) : hands.Load == Good.None ? Texts["hands.empty"] : Texts[$"units.{hands.Load}", hands.Amount];
            var tool = hands.Tool == Good.None ? Texts["hands.no-tool"] : PersonWords.Hands(World, Texts, id, isTool: true);
            slots.AddChild(TipLayer.For(new HandSlot(cart is not null ? _studio.OfCart() : hands.Load == Good.None ? null : _studio.Of(hands.Load)) { Name = "Load" }, () => new(TopBar.Capital(load), Texts["hands.load.help"])));
            slots.AddChild(TipLayer.For(new HandSlot(hands.Tool == Good.None ? null : _studio.Of(hands.Tool)) { Name = "Tool" }, () => new(TopBar.Capital(tool), Texts["hands.tool.help"])));
            text.Text = TopBar.Capital(load);
            text.AddThemeColorOverride("font_color", cart is null && hands.Load == Good.None ? Style.SoftInk : Style.Ink);
            (weight.Text, weight.Visible) = (Texts["hands.weight", hands.Weight, most], cart is null);
        });
        return Titled("hands.title", Style.Row(Style.Near, slots, Style.Column(0, text, weight)));
    }

    // The picture of the workplace leads there. The second line is the skill, and the third says who chose the work.
    private VBoxContainer Work(int id)
    {
        var entity = new Entity(id);
        var place = Style.Row(0);
        var before = -1;
        _live.Add(() =>
        {
            var workplace = World.TryGet<Job>(entity, out var job) && World.Has<Building>(new(job.Workplace)) ? job.Workplace : 0;
            if (workplace == before)
            {
                return;
            }
            before = workplace;
            Style.Clear(place);
            if (workplace != 0 && World.TryGet<Building>(new(workplace), out var building))
            {
                place.AddChild(new SlotButton(Slot, "", () => Visit(workplace), _studio.Of(building))
                {
                    Name = "Workplace",
                    Tip = () => new(BuildingWords.Name(World, Texts, building), BuildingWords.StateBesideGoods(World, Texts, workplace)),
                });
            }
        });
        var skill = Live(Style.Text("", Style.Small, Style.SoftInk), () => PersonWords.BestSkill(World, id) is { } best ? $"{Texts[$"skill.{best.Skill}"]} {best.Level / 10} %" : "");
        var chosen = Live(Style.Text(Texts["work.chosen"], Style.Small, Style.SoftInk), () => World.TryGet<Job>(entity, out var job) && job.ByOrder ? Texts["work.chosen"] : "");
        _live.Add(() => (skill.Visible, chosen.Visible) = (skill.Text.Length > 0, chosen.Text.Length > 0));
        var words = Style.Column(0, Live(Style.Paragraph("", WorkWide, Style.Body), () => World.Has<Citizen>(entity) ? PersonWords.Job(World, Texts, id) : ""), skill, chosen);
        TipLayer.For(words, () => World.TryGet<Citizen>(entity, out var citizen)
            ? new(Texts["body"], Texts["body.values", citizen.Strength, citizen.Speed, citizen.Fitness, Body.MostWeight(citizen, World.Now)], Texts[PersonWords.BestSkill(World, id)?.Skill == Skill.Fighting ? "skill.help.Fighting" : "skill.help"])
            : new(""));
        return Titled("work.title", Style.Row(Style.Near, place, words));
    }

    // The home first, and then a face for each relative with the word for the kin. A click goes there.
    private VBoxContainer Kin(int id)
    {
        var row = Style.Row(Style.Tight);
        var before = "";
        _live.Add(() =>
        {
            var home = FamilyWords.HomeOf(World, id);
            var family = FamilyWords.Of(World, id);
            var now = $"{home}|{string.Join(',', family.Select(relative => $"{relative.Id}{Looks.IsWarm(World, relative.Id)}"))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            if (home != 0 && World.TryGet<Building>(new(home), out var building))
            {
                row.AddChild(new SlotButton(Slot, "", () => Visit(home), _studio.Of(building))
                {
                    Name = "Home",
                    SizeFlagsVertical = SizeFlags.ShrinkBegin,
                    Tip = () => new(BuildingWords.Name(World, Texts, building), TopBar.Capital(HomeWords.Food(World, Texts, home))),
                });
            }
            else
            {
                row.AddChild(Style.Row(5, new Glyph(Sign.Bed, 20, Style.Bad), Style.Text(Texts["home.none"], Style.Body, Style.Bad)));
            }
            foreach (var (relative, number) in family.Take(MostRelatives).Select((relative, number) => (relative, number)))
            {
                var word = Style.Text(Texts[$"kin.{relative.Kin}"], Style.Small, Style.SoftInk);
                word.HorizontalAlignment = HorizontalAlignment.Center;
                var face = Face(relative.Id, Slot, Texts[$"kin.{relative.Kin}"], () => Visit(relative.Id));
                (face.Name, face.SizeFlagsHorizontal) = ($"Relative{number}", SizeFlags.ShrinkCenter);
                var cell = Style.Column(0, face, word);
                cell.CustomMinimumSize = new(KinWide, 0);
                row.AddChild(cell);
            }
            if (family.Count > MostRelatives)
            {
                var rest = string.Join('\n', family.Skip(MostRelatives).Select(relative => $"{PersonWords.Name(World, Texts, relative.Id)}: {Texts[$"kin.{relative.Kin}"]}"));
                row.AddChild(TipLayer.For(Style.Text($"+{family.Count - MostRelatives}", Style.Body, Style.SoftInk), () => new(Texts["kin"], rest)));
            }
            else if (family.Count == 0)
            {
                row.AddChild(Style.Text(Texts["kin.none"], Style.Small, Style.SoftInk));
            }
        });
        return Titled("kin.title", row);
    }

    // The player wants to see the place or the person, and not only its panel.
    private void Visit(int thing)
    {
        _play.Selection.Click(thing, false);
        _play.GoTo([thing]);
    }

    private VBoxContainer Titled(string key, Control part) => Style.Column(3, Style.Text(Texts[key], Style.Small, Style.TerracottaDark), part);
}
