using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

public sealed class UpdatesTests : IDisposable
{
    private const string Asset = "terra-imperii-windows-x64.zip";
    private readonly string _root = Directory.CreateTempSubdirectory("terra-updates-").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public void Dispose()
    {
        _key.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private string PublicKey => Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo());

    private string Sign(string text) => Convert.ToBase64String(
        _key.SignData(Encoding.UTF8.GetBytes(text), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

    internal static byte[] Zip(string entry = "game.txt")
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
            writer.Write("new game");
        }
        return stream.ToArray();
    }

    private static string Sums(string version, byte[] zip) =>
        $"# version {version}\n{Convert.ToHexStringLower(SHA256.HashData(zip))}  {Asset}\n";

    private void Version(string version, bool started = true)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "versions", version)).FullName;
        if (started)
        {
            File.WriteAllText(Path.Combine(folder, InstalledVersions.StartedFile), "");
        }
    }

    [Theory]
    [InlineData("0.10.0", "0.9.9", true)]
    [InlineData("v1.0.0", "0.99.99", true)]
    [InlineData("1.2.3", "1.2.3", false)]
    [InlineData("1.2.2", "1.2.3", false)]
    public void A_version_is_newer_by_number_not_by_text(string candidate, string current, bool newer) =>
        Assert.Equal(newer, GameVersion.Parse(candidate) > GameVersion.Parse(current));

    [Fact]
    public void A_signed_release_installs_beside_the_old_version()
    {
        var zip = Zip();
        var sums = Sums("0.2.0", zip);
        new ReleaseInstaller(_root, PublicKey).Install("0.2.0", Asset, sums, Sign(sums), new MemoryStream(zip));
        Assert.Equal("new game", File.ReadAllText(Path.Combine(_root, "versions", "0.2.0", "game.txt")));
    }

    // Made one time with the same calls as scripts/new-release-key.ts and scripts/sign-release.ts.
    [Fact]
    public void A_signature_from_the_release_script_is_valid()
    {
        const string key = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEapF9wVE066LuO4y9sNwDEBLtKFIuV3NN3B+A6G/kIB6dq+e2KWFqxk8upq0/rqZp9f+Ypp4zF97Stfuuaz6/Uw==";
        const string signature = "MEUCIQDJzOsiU3BVDivJPL6CExtTlBZ2kUtdMCnKHGUO/IddsAIgfQBpBj9jzgAeQRcWSIk8taYVFdQSA/yPdr4pQSUanPc=";
        var zip = Encoding.UTF8.GetBytes("zip");
        var sums = Sums("0.2.0", zip);
        // The signature passes, so the first problem is the zip itself.
        var error = Assert.ThrowsAny<InvalidDataException>(
            () => new ReleaseInstaller(_root, key).Install("0.2.0", Asset, sums, signature, new MemoryStream(zip)));
        Assert.DoesNotContain("signature", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("hash", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_release_with_a_wrong_signature_is_refused()
    {
        var zip = Zip();
        var sums = Sums("0.2.0", zip);
        var signature = Sign(sums + "x");
        AssertRefused(() => new ReleaseInstaller(_root, PublicKey).Install("0.2.0", Asset, sums, signature, new MemoryStream(zip)));
    }

    [Fact]
    public void A_changed_file_is_refused()
    {
        var sums = Sums("0.2.0", Zip());
        AssertRefused(() => new ReleaseInstaller(_root, PublicKey).Install("0.2.0", Asset, sums, Sign(sums), new MemoryStream([1, 2, 3])));
    }

    [Fact]
    public void An_old_signed_release_under_a_new_name_is_refused()
    {
        var zip = Zip();
        var sums = Sums("0.1.0", zip);
        AssertRefused(() => new ReleaseInstaller(_root, PublicKey).Install("0.2.0", Asset, sums, Sign(sums), new MemoryStream(zip)));
    }

    [Fact]
    public void A_file_outside_the_version_folder_is_refused()
    {
        var zip = Zip("../../evil.txt");
        var sums = Sums("0.2.0", zip);
        AssertRefused(() => new ReleaseInstaller(_root, PublicKey).Install("0.2.0", Asset, sums, Sign(sums), new MemoryStream(zip)));
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
    }

    private void AssertRefused(Action install)
    {
        Assert.ThrowsAny<Exception>(install);
        Assert.False(Directory.Exists(Path.Combine(_root, "versions", "0.2.0")));
    }

    [Theory]
    [InlineData("1.2")]
    [InlineData("next")]
    public void A_text_that_is_not_a_version_is_an_error(string text) =>
        Assert.Throws<FormatException>(() => GameVersion.Parse(text));

    [Fact]
    public void A_started_version_is_trusted_from_then_on()
    {
        Version("0.1.0");
        Version("0.2.0", started: false);
        var versions = new InstalledVersions(_root);
        versions.MarkStarted("0.2.0");
        Assert.Equal("0.2.0 0.2.0 0.2.0", string.Join(" ", versions.PickForStart(), versions.PickForStart(), versions.PickForStart()));
    }

    [Fact]
    public void Nothing_starts_when_nothing_is_installed() => Assert.Null(new InstalledVersions(_root).PickForStart());

    [Fact]
    public void The_newest_version_starts()
    {
        Version("0.9.0");
        Version("0.10.0", started: false);
        Assert.Equal("0.10.0", new InstalledVersions(_root).PickForStart());
    }

    [Fact]
    public void A_new_version_that_never_starts_gives_way_to_the_old_one_after_two_tries()
    {
        Version("0.1.0");
        Version("0.2.0", started: false);
        var versions = new InstalledVersions(_root);
        Assert.Equal("0.2.0 0.2.0 0.1.0", string.Join(" ", versions.PickForStart(), versions.PickForStart(), versions.PickForStart()));
    }

    [Fact]
    public void The_only_version_always_gets_another_try()
    {
        Version("0.1.0", started: false);
        var versions = new InstalledVersions(_root);
        Assert.Equal("0.1.0 0.1.0 0.1.0", string.Join(" ", versions.PickForStart(), versions.PickForStart(), versions.PickForStart()));
    }

    [Fact]
    public void Cleanup_keeps_the_running_version_and_one_older_version()
    {
        foreach (var version in (string[])["0.1.0", "0.2.0", "0.3.0"])
        {
            Version(version);
        }
        new InstalledVersions(_root).RemoveOld("0.3.0");
        Assert.Equal(["0.2.0", "0.3.0"], Directory.GetDirectories(Path.Combine(_root, "versions")).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void A_folder_that_is_not_a_version_is_ignored()
    {
        Version("0.1.0");
        Version("0.2.0.tmp");
        Assert.Equal("0.1.0", new InstalledVersions(_root).PickForStart());
    }
}
