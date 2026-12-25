using Godot;
using Terra.Play.Selections;
using Terra.Play.Stories;
using Terra.Sim.Core;
using Terra.Sim.Lives;

namespace Terra.Game.Interface;

/// <summary>The story of a life, for a person and for a grave.</summary>
internal sealed partial class SelectionPanel
{
    private const float StoryWide = 340;

    // A few lines. The tip has the whole life with the years.
    private VBoxContainer Story(int id)
    {
        var list = Style.Column(2);
        list.Name = "Story";
        list.CustomMinimumSize = new(StoryWide, 0);
        var before = "";
        _live.Add(() =>
        {
            var lines = StoryWords.InBrief(World, Texts, id);
            var isRemembered = World.Has<Remembered>(new(id));
            var now = $"{string.Join('|', lines)}|{isRemembered}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(list);
            var title = Style.Text(Texts["story"], Style.Name, Style.TerracottaDark, true);
            list.AddChild(TipLayer.For(
                isRemembered ? Style.Row(6, title, new Glyph(Sign.Remember, 18, Style.TerracottaDark)) : Style.Row(6, title),
                () => new(Texts["story"], string.Join('\n', StoryWords.WithYears(World, Texts, id)))));
            foreach (var line in lines)
            {
                list.AddChild(Style.Paragraph(line, StoryWide, Style.Small));
            }
            if (lines.Count == 0)
            {
                list.AddChild(Style.Text(Texts["story.none"], Style.Small, Style.SoftInk));
            }
        });
        return list;
    }

    private VBoxContainer GraveOf(int id)
    {
        var grave = World.Get<Grave>(new(id));
        return Style.Column(8, Card(_studio.Of(grave), () => StoryWords.NameOn(World, Texts, id), () => StoryWords.Years(Texts, grave)), Story(id));
    }
}
