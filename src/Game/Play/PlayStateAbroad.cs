using Terra.Play.Diplomacy;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the player does with the other city.</summary>
internal sealed partial class PlayState
{
    /// <summary>The other city of the map, or null.</summary>
    public int? Neighbor { get; } = RelationWords.Neighbor(world);

    /// <summary>
    /// Also what our people do not see. Only the words about the relation read it. The name, the place and the age of our news
    /// must come from <see cref="NeighborNews"/>, which tells no secret.
    /// </summary>
    public SimWorld Whole => clock.Whole;

    /// <summary>The page about the neighbor is on the screen.</summary>
    public bool IsRelationOpen
    {
        get;
        set
        {
            field = value;
            IsDealsOpen = false;

            // All pages have the same place on the screen.
            IsLifeOpen &= !value;
            IsKnowledgeOpen &= !value;
        }
    }

    /// <summary>The page of the deals takes the place of the page about the neighbor.</summary>
    public bool IsDealsOpen { get; private set; }

    /// <summary>The deal that the player puts together. It stays when the page closes.</summary>
    public DealDraft Draft => field ??= new(Neighbor ?? 0);

    public void OpenDeals() => IsDealsOpen = IsRelationOpen;

    public void CloseDeals() => IsDealsOpen = false;

    public void ToggleRelation() => IsRelationOpen = !IsRelationOpen && Neighbor is not null;

    /// <summary>Goes to the messenger who waits. The panel of the selection shows the words and the answers.</summary>
    public void Talk()
    {
        if (MessengerWords.Waiting(world) is { } person)
        {
            IsRelationOpen = false;
            Selection.Set([person]);
            GoTo([person]);
        }
    }

    /// <summary>Tells the messenger the answer. The own city of the messenger hears it only later.</summary>
    public void Reply(int person, Choice choice)
    {
        Give([MessengerWords.Answer(person, choice)]);
        Say(texts["said.answer"]);
        Selection.Click(0, false);
    }

    /// <summary>Moves the camera to the other city, where we last saw it.</summary>
    public void VisitNeighbor()
    {
        if (Neighbor is { } city && NeighborNews.Place(Whole, city) is { } place)
        {
            LookAt(place);
        }
    }

    public void LookAt(Position at) => camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
}
