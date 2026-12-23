using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Shell;

/// <summary>Closes the game when its sounds are gone. Use it instead of `GetTree().Quit()` where the game can have sound.</summary>
internal static class Closing
{
    // A computer with no working sound must close too.
    private const ulong MostMicroseconds = 500_000;

    /// <summary>The game waits for its last sound. Nothing new may begin.</summary>
    public static bool HasBegun { get; private set; }

    /// <summary>
    /// The thread of the sound returns a stopped sound in its next step, and only a frame of the game can free it. A game
    /// that quits before that frame leaves the sounds in the memory.
    /// </summary>
    public static async void Quit(SceneTree? tree, int code = 0)
    {
        // Some callers ask in each frame. A second call must not end the wait of the first one.
        // A node of an old city has no tree, and it must not close the new one.
        if (HasBegun || tree is null)
        {
            return;
        }
        HasBegun = true;

        // A video ends with the last frame of its trip.
        if (Sounds.StopAll(tree) && Engine.GetWriteMoviePath().Length == 0)
        {
            var end = Time.GetTicksUsec() + MostMicroseconds;

            // The first step can already run at the moment of the stop, so only the second one is sure.
            for (var step = 0; step < 2; step++)
            {
                var from = Time.GetTicksUsec();
                do
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
                while (AudioServer.GetTimeSinceLastMix() * 1_000_000 >= Time.GetTicksUsec() - from && Time.GetTicksUsec() < end);
            }
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        tree.Quit(code);
    }
}
