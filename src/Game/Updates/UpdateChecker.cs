using Godot;
using Terra.Game.Shell;
using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// Looks for a new version at the start and every few hours. The new version goes in its own folder,
/// and the launcher opens it the next time. The game that runs now never changes.
/// </summary>
public sealed partial class UpdateChecker : Node
{
    private const double HoursBetweenChecks = 4;

    // The install test signs its releases with its own key.
    private static string? TestKey => System.Environment.GetEnvironmentVariable("TERRA_UPDATE_TEST_KEY");

    private readonly CancellationTokenSource _closing = new();

    public override void _Ready()
    {
        // Only an installed copy updates itself. The launcher sets this variable.
        if (System.Environment.GetEnvironmentVariable("TERRA_INSTALL_ROOT") is not { Length: > 0 } root)
        {
            return;
        }
        var versions = new InstalledVersions(root);
        versions.MarkStarted(Hud.Version);
        _ = Task.Run(() => CheckForever(root, versions, _closing.Token));
    }

    public override void _ExitTree() => _closing.Cancel();

    private async Task CheckForever(string root, InstalledVersions versions, CancellationToken closing)
    {
        try
        {
            versions.RemoveOld(Hud.Version);
            while (true)
            {
                await CheckOnce(root, closing);
                if (Arguments.Value("quit-after-update-check") is not null)
                {
                    GetTree().CallDeferred(SceneTree.MethodName.Quit);
                    return;
                }
                await Task.Delay(TimeSpan.FromHours(HoursBetweenChecks), closing);
            }
        }
        catch (OperationCanceledException)
        {
            // The game closes.
        }
    }

    private static async Task CheckOnce(string root, CancellationToken closing)
    {
        try
        {
            var found = await new ReleaseFeed(root, TestKey ?? ReleaseKey.Public).InstallNewest(Hud.Version, closing);
            GD.Print(found is null ? "UPDATE none" : $"UPDATE installed {found}");
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // No network, or a bad release. The game works without the update, and tries again later.
            GD.PushWarning($"The update failed: {error.Message}");
        }
    }
}
