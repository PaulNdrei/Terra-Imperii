namespace Terra.Play.Achievements;

/// <summary>
/// The profile of this program. It writes beside the picture, one change after another. What the disk did not take waits
/// for the next change, and for the end.
/// </summary>
/// <param name="file">The file, or null for a game that must not touch the profile of the player, such as a picture.</param>
public sealed class ProfileKeeper(ProfileFile? file)
{
    private readonly Lock _lock = new();
    private Task _work = Task.CompletedTask;
    private Profile _known = file?.Look() ?? Profile.Empty;
    private Profile _waiting = Profile.Empty;

    /// <summary>All that the player got, also what is not on the disk yet.</summary>
    public Profile Now
    {
        get
        {
            lock (_lock)
            {
                return _known.With(_waiting);
            }
        }
    }

    public bool CanKeep => file is not null;

    /// <summary>The last problem with the disk, or null when all is written.</summary>
    public Exception? Problem { get; private set; }

    public void Give(Profile more)
    {
        lock (_lock)
        {
            _waiting = _waiting.With(more);
        }
        _work = _work.ContinueWith(_ => Write(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    /// <summary>Joins a file of another computer. It throws as <see cref="ProfileFile.Import"/>.</summary>
    public void Import(string from)
    {
        Wait();
        if (file?.Import(from) is { } all)
        {
            lock (_lock)
            {
                _known = all;
            }
        }
    }

    /// <summary>Reads the disk again, because another copy of the game can have written there.</summary>
    public void Refresh()
    {
        Wait();
        if (file?.Look() is { } disk)
        {
            lock (_lock)
            {
                _known = _known.With(disk);
            }
        }
    }

    public void Export(string target)
    {
        Refresh();
        Saves.SaveFolder.Put(target, Now.Write());
    }

    /// <summary>Waits until the disk has it, or refused it.</summary>
    public void Wait() => _work.Wait();

    /// <summary>The end of a city or of the program: one more try for what the disk refused.</summary>
    public void Finish()
    {
        Wait();
        if (Problem is not null)
        {
            Write();
        }
    }

    private void Write()
    {
        if (file is null)
        {
            return;
        }
        Profile more;
        lock (_lock)
        {
            more = _waiting;
        }
        try
        {
            var all = file.Add(more);
            lock (_lock)
            {
                // Something new can come during the writing. It stays until its own turn.
                _known = all;
                _waiting = ReferenceEquals(_waiting, more) ? Profile.Empty : _waiting;
            }
            Problem = null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Problem = error;
        }
    }
}
