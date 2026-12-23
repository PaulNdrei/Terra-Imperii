using Terra.Play.History;

namespace Terra.Game.Play;

/// <summary>What the player does with the page about the life of the city.</summary>
internal sealed partial class PlayState
{
    /// <summary>The page about our own city is on the screen.</summary>
    public bool IsLifeOpen { get; private set; }

    /// <summary>A page takes the left side of the screen.</summary>
    public bool IsPageOpen => IsLifeOpen || IsRelationOpen;

    public LifePage LifePage { get; private set; }

    /// <summary>How much of the past the player wants to see. It stays for the next time.</summary>
    public LifeTime LifeTime { get; set; }

    public void ToggleLife()
    {
        if (IsLifeOpen)
        {
            ClosePages();
            return;
        }
        OpenLife(LifePage);
    }

    public void OpenLife(LifePage page)
    {
        IsRelationOpen = false;
        (IsLifeOpen, LifePage) = (true, page);
    }

    public void ClosePages()
    {
        IsRelationOpen = false;
        IsLifeOpen = false;
    }

    /// <summary>A click on a line of the page: it goes to the place, or selects the people.</summary>
    public void Follow(LifeRow row)
    {
        if (row.Notice is { } notice)
        {
            ClosePages();
            Help(notice);
        }
        else if (row.Things.Count > 0)
        {
            ClosePages();
            Selection.Set(row.Things);
            GoTo(row.Things);
        }
    }
}
