using System.Diagnostics;
using Terra.Updates;

// The shortcut of the player opens this program. It starts the newest version of the game.
var root = Path.GetDirectoryName(Environment.ProcessPath)!;
var versions = new InstalledVersions(root);
var version = versions.PickForStart();
if (version is null)
{
    Console.Error.WriteLine($"No version of Terra Imperii is installed in {root}.");
    return 1;
}
var program = OperatingSystem.IsWindows() ? "TerraImperiiGame.exe" : "TerraImperiiGame.x86_64";
var start = new ProcessStartInfo(Path.Combine(versions.FolderOf(version), program)) { UseShellExecute = false };
foreach (var argument in args)
{
    start.ArgumentList.Add(argument);
}
start.Environment["TERRA_INSTALL_ROOT"] = root;
using var game = Process.Start(start);
return 0;
