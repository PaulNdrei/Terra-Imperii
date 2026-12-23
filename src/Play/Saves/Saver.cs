using System.Collections.Concurrent;
using Terra.Sim.Core;
using Terra.Sim.Saves;

namespace Terra.Play.Saves;

/// <summary>How a save ended. Without an error, the file is complete.</summary>
public sealed record SaveResult(SaveKind Kind, Exception? Error);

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
    public void Save(SaveKind kind, World world, SaveHeader header, Func<byte[]> picture)
    {
        var copy = world.Copy([]);
        _work = _work.ContinueWith(
            _ =>
            {
                try
                {
                    folder.Write(kind, copy, header, picture());
                    _done.Enqueue(new(kind, null));
                }
                catch (Exception error)
                {
                    _done.Enqueue(new(kind, error));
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
