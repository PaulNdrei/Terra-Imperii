using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Terra.Updates;

/// <summary>
/// Checks a downloaded release and puts it in its own version folder. The signature covers
/// SHA256SUMS. That file names the version and the hash of each file.
/// </summary>
public sealed class ReleaseInstaller(string root, string publicKey)
{
    public void Install(string version, string asset, string checksums, string signature, Stream zip)
    {
        Verify(version, asset, checksums, signature, zip);
        var target = new InstalledVersions(root).FolderOf(version);
        var work = $"{target}.tmp";
        if (Directory.Exists(work))
        {
            Directory.Delete(work, recursive: true);
        }
        Directory.CreateDirectory(work);
        try
        {
            // ExtractToDirectory refuses a file that would land outside the folder.
            ZipFile.ExtractToDirectory(zip, work);
            Directory.Move(work, target);
        }
        catch
        {
            Directory.Delete(work, recursive: true);
            throw;
        }
    }

    private void Verify(string version, string asset, string checksums, string signature, Stream zip)
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
        var signed = key.VerifyData(
            Encoding.UTF8.GetBytes(checksums),
            Convert.FromBase64String(signature.Trim()),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);
        if (!signed)
        {
            throw new InvalidDataException("The signature of the release is wrong.");
        }
        var lines = checksums.Split('\n');
        // The release name on GitHub is not signed. This line is.
        if (lines[0] != $"# version {version}")
        {
            throw new InvalidDataException($"The signed files are not version {version}.");
        }
        zip.Position = 0;
        var hash = Convert.ToHexStringLower(SHA256.HashData(zip));
        zip.Position = 0;
        if (!lines.Contains($"{hash}  {asset}"))
        {
            throw new InvalidDataException($"{asset} does not match its signed hash.");
        }
    }
}
