using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

public sealed class FeedTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("terra-feed-").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly FakeServer _server = new();

    public void Dispose()
    {
        _key.Dispose();
        _server.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public List<string> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            Asked.Add(path);
            return Task.FromResult(Files.TryGetValue(path, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private Task<string?> Install(string running) =>
        new ReleaseFeed(_root, Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo()), _server, "https://feed.test/latest")
            .InstallNewest(running, TestContext.Current.CancellationToken);

    private void Publish(string version)
    {
        var zip = UpdatesTests.Zip();
        var sums = $"# version {version}\n{Convert.ToHexStringLower(SHA256.HashData(zip))}  {ReleaseFeed.AssetName}\n";
        var signature = Convert.ToBase64String(
            _key.SignData(Encoding.UTF8.GetBytes(sums), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));
        _server.Files["/zip"] = zip;
        _server.Files["/sums"] = Encoding.UTF8.GetBytes(sums);
        _server.Files["/sig"] = Encoding.UTF8.GetBytes(signature);
        object Asset(string name, string path) => new { name, browser_download_url = $"https://feed.test{path}" };
        _server.Files["/latest"] = JsonSerializer.SerializeToUtf8Bytes(new
        {
            tag_name = $"v{version}",
            assets = new[] { Asset(ReleaseFeed.AssetName, "/zip"), Asset("SHA256SUMS", "/sums"), Asset("SHA256SUMS.sig", "/sig") },
        });
    }

    [Fact]
    public async Task A_newer_release_is_installed()
    {
        Publish("0.2.0");
        Assert.Equal("0.2.0", await Install("0.1.0"));
        Assert.True(File.Exists(Path.Combine(_root, "versions", "0.2.0", "game.txt")));
        Assert.Empty(Directory.GetFiles(_root, "*.tmp"));
    }

    [Theory]
    [InlineData("0.2.0")]
    [InlineData("0.3.0")]
    public async Task The_game_downloads_nothing_when_it_is_new_enough(string running)
    {
        Publish("0.2.0");
        Assert.Null(await Install(running));
        Assert.Equal(["/latest"], _server.Asked);
    }

    [Fact]
    public async Task An_update_that_waits_for_the_next_start_is_not_downloaded_again()
    {
        Publish("0.2.0");
        await Install("0.1.0");
        _server.Asked.Clear();
        Assert.Null(await Install("0.1.0"));
        Assert.Equal(["/latest"], _server.Asked);
    }
}
