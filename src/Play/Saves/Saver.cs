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
public sealed class Saver(SaveFolder folder) : IDisposable
{
    private readonly ConcurrentQueue<SaveResult> _done = new();
    private Task _work = Task.CompletedTask;

    public bool IsBusy => !_work.IsCompleted;

    /// <param name="kind">Who asked for it.</param>
    /// <param name="world">The world of the picture. Call this from the thread that changes it.</param>
    /// <param name="header">What the list shows.</param>
    /// <param name="picture">Makes the small picture, in the other thread.</param>
    /// <param name="target">A file in another place, for an export.</param>
    public void Save(SaveKind kind, World world, SaveHeader header, Func<byte[]> picture, string? target = null)
    {
        var copy = world.Copy([]);
        _work = _work.ContinueWith(
            _ =>
            {
                try
                {
                    if (target is null)
                    {
                        folder.Write(kind, copy, header, picture());
                    }
                    else
                    {
                        SaveFolder.Put(target, SaveFile.Write(copy, header, picture()));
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

    /// <summary>Waits until each save is on the disk. The game calls it before it closes.</summary>
    public void Wait() => _work.Wait();

    public bool TryTake(out SaveResult result) => _done.TryDequeue(out result!);

    public void Dispose() => Wait();
}
