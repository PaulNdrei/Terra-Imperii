using Terra.Play.Diplomacy;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Game.Play;

/// <summary>What the player does with the other cities.</summary>
internal sealed partial class PlayState
{
    private int _chosen;

    /// <summary>The other cities that we know.</summary>
    public IReadOnlyList<int> Neighbors => RelationWords.Neighbors(world);

    /// <summary>The neighbor of the page: the last one that the player opened, or the first one. It is null for a city that is alone.</summary>
    public int? Neighbor => Neighbors is { Count: > 0 } known ? known.Contains(_chosen) ? _chosen : known[0] : null;

    /// <summary>The page about the neighbor is on the screen.</summary>
    public bool IsRelationOpen
    {
        get;
        set
        {
            field = value;

            // Both pages have the same place on the screen.
            IsLifeOpen &= !value;
        }
    }

    public void ToggleRelation() => IsRelationOpen = !IsRelationOpen && Neighbor is not null;

    /// <summary>Opens the page about this neighbor.</summary>
    public void OpenRelation(int city) => (_chosen, IsRelationOpen) = (city, true);

    /// <summary>The flag of a neighbor opens its page, and closes it when it is there already.</summary>
    public void ToggleRelation(int city)
    {
        if (IsRelationOpen && Neighbor == city)
        {
            IsRelationOpen = false;
            return;
        }
        OpenRelation(city);
    }

    /// <summary>Goes to the messenger of this neighbor who waits. The panel of the selection shows the words and the answers.</summary>
    public void Talk(int city)
    {
        if (MessengerWords.Waiting(world, city) is { } person)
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

    /// <summary>Moves the camera to another city.</summary>
    public void Visit(int city) => LookAt(Ownership.Middle(world, city));

    public void LookAt(Position at) => camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
}
