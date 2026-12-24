using System.Collections.Concurrent;
using Terra.Sim.Core;
using Terra.Sim.Saves;

namespace Terra.Play.Saves;

/// <summary>How a save ended. Without an error, the file is complete.</summary>
public sealed record SaveResult(SaveKind Kind, string? Target, Exception? Error);

/// <summary>
/// Writes saves beside the picture. The copy of the world takes no time, because both worlds share their lists until one of
/// them changes. The saves go one after another.
/// </summary>
/// <param name="folder">Where the saves go.</param>
/// <param name="last">The moment that a file already has, for a loaded city. A new city has none.</param>
public sealed class Saver(SaveFolder folder, ((long, int) Moment, FileMark File)? last) : IDisposable
{
    private readonly Lock _lock = new();
    private ((long, int) Moment, FileMark File)? _last = last;
    private readonly ConcurrentQueue<SaveResult> _done = new();
    private Task _work = Task.CompletedTask;

    /// <summary>What the last good save of this game told about the player, or null before the first one.</summary>
    public SaveHeader? Saved { get; private set; }

    public bool IsBusy => !_work.IsCompleted;

    /// <param name="kind">Who asked for it.</param>
    /// <param name="world">The world of the picture. Call this from the thread that changes it.</param>
    /// <param name="header">What the list shows.</param>
    /// <param name="picture">Makes the small picture, in the other thread.</param>
    /// <param name="target">A file in another place, for an export.</param>
    public void Save(SaveKind kind, World world, SaveHeader header, Func<byte[]> picture, string? target = null)
    {
        var (copy, moment) = (world.Copy([]), world.Moment);
        _work = _work.ContinueWith(
            _ =>
            {
                try
                {
                    if (target is null)
                    {
                        var file = folder.Write(kind, copy, header, Picture(picture));
                        lock (_lock)
                        {
                            (_last, Saved) = ((moment, file), header);
                        }
                    }
                    else
                    {
                        SaveFolder.Put(target, SaveFile.Write(copy, header, Picture(picture)));
                    }
                    _done.Enqueue(new(kind, target, null));
                }
                catch (Exception error)
                {
                    _done.Enqueue(new(kind, target, error));
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
    }

    // The picture is only for the list. A problem of the graphics card must not cost the city.
    private static byte[] Picture(Func<byte[]> take)
    {
        try
        {
            return take();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return [];
        }
    }

    /// <summary>The file of this moment of the city, or null when nobody saved it, or the file is gone or has another city.</summary>
    public FileMark? FileOf(World world)
    {
        lock (_lock)
        {
            return _last is { } last && last.Moment == world.Moment && last.File.IsThere ? last.File : null;
        }
    }

    /// <summary>The player loses nothing when the game closes now.</summary>
    public bool IsSafe(World world) => FileOf(world) is not null;

    /// <summary>Waits until each save is on the disk. The game calls it before it closes.</summary>
    public void Wait() => _work.Wait();

    public bool TryTake(out SaveResult result) => _done.TryDequeue(out result!);

    public void Dispose() => Wait();
}
