using System.Net.Http.Headers;
using System.Text.Json;

namespace Terra.Updates;

/// <summary>Finds the newest release on GitHub, downloads it and installs it.</summary>
public sealed class ReleaseFeed(string root, string publicKey, HttpMessageHandler? handler = null, string? address = null)
{
    private const string Latest = "https://api.github.com/repos/guplem/Terra-Imperii/releases/latest";

    public static string AssetName =>
        OperatingSystem.IsWindows() ? "terra-imperii-windows-x64.zip" : "terra-imperii-linux-x64.zip";

    /// <summary>The version that it installed, or null when this copy is already the newest.</summary>
    public async Task<string?> InstallNewest(string running, CancellationToken cancel)
    {
        using var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("TerraImperii", running));
        client.Timeout = TimeSpan.FromMinutes(30);
        // A test install reads its releases from a local server. The signature is still necessary.
        var feed = address ?? Environment.GetEnvironmentVariable("TERRA_UPDATE_FEED") ?? Latest;
        using var release = JsonDocument.Parse(await client.GetStringAsync(new Uri(feed), cancel));
        var version = release.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v');
        if (GameVersion.Parse(version) <= GameVersion.Parse(running) || new InstalledVersions(root).Has(version))
        {
            return null;
        }
        var links = release.RootElement.GetProperty("assets").EnumerateArray().ToDictionary(
            asset => asset.GetProperty("name").GetString()!,
            asset => new Uri(asset.GetProperty("browser_download_url").GetString()!));
        var checksums = await client.GetStringAsync(links["SHA256SUMS"], cancel);
        var signature = await client.GetStringAsync(links["SHA256SUMS.sig"], cancel);
        var download = Path.Combine(root, $"download-{Environment.ProcessId}.tmp");
        await using var zip = new FileStream(
            download, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 1 << 20, FileOptions.DeleteOnClose);
        await using (var body = await client.GetStreamAsync(links[AssetName], cancel))
        {
            await body.CopyToAsync(zip, cancel);
        }
        new ReleaseInstaller(root, publicKey).Install(version, AssetName, checksums, signature, zip);
        return version;
    }
}
