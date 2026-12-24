using System.IO.Compression;
using System.Text;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// A newer game has names that this one does not know. Its file is whole, so the player reads "newer" and not "damaged".
public sealed class NewerSaveTests
{
    private static World One()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Building(BuildingType.Mill, 3, 4, 0));
        return world;
    }

    private static byte[] Unpacked(byte[] payload)
    {
        using var stream = new BrotliStream(new MemoryStream(payload), CompressionMode.Decompress);
        using var open = new MemoryStream();
        stream.CopyTo(open);
        return open.ToArray();
    }

    // The file of a game that calls something by another name. Both names have the same length, so all else stays.
    private static byte[] FileWith(string name, string other, int? format = null)
    {
        var bytes = Unpacked(SaveFile.Payload(One()));
        var (old, text) = (Encoding.UTF8.GetBytes(name), Encoding.UTF8.GetBytes(other));
        Assert.Equal(old.Length, text.Length);
        var at = bytes.AsSpan().IndexOf(old);
        Assert.True(at >= 0, $"The save has no {name}.");
        text.CopyTo(bytes, at);
        return File(bytes, format);
    }

    private static byte[] File(byte[] world, int? format = null)
    {
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.Fastest, true))
        {
            stream.Write(world);
        }
        return SaveFile.Pack(new SaveHeader { Format = format ?? SaveSteps.Newest }, [], packed.ToArray());
    }

    private static SaveProblem Problem(byte[] file) => Assert.Throws<SaveException>(() => SaveFile.Read(file, [])).Problem;

    [Theory]
    [InlineData("Mill", "Moon")] // The building of the city.
    [InlineData("Bakery", "Brewer")] // A building that the city does not have. A notice can speak of it with its number only.
    [InlineData("DrawBow", "DrawNet")] // The act of a strike keeps an attack as a number.
    [InlineData("WellPulley", "WellBucket")] // A notice keeps a piece of knowledge as a number.
    [InlineData("Buildings.Building", "Buildings.Workshop")] // A record or an enum.
    [InlineData("Builders", "Founders")] // A field that this game needs, and the newer one has no more.
    public void An_unknown_name_in_a_whole_file_means_that_the_file_is_newer(string name, string other)
    {
        Assert.Equal(SaveProblem.Newer, Problem(FileWith(name, other)));

        // The names of an old format do not change any more. So here the file, or a step, is wrong.
        Assert.Equal(SaveProblem.Damaged, Problem(FileWith(name, other, SaveSteps.Newest - 1)));
    }

    [Fact]
    public void An_unknown_name_in_a_file_with_a_broken_byte_is_damage()
    {
        var file = FileWith("Mill", "Moon");
        file[^40] ^= 1;
        Assert.Equal(SaveProblem.Damaged, Problem(file));
    }

    [Fact]
    public void The_same_file_with_known_names_opens() =>
        Assert.Equal(BuildingType.Mill, SaveFile.Read(File(Unpacked(SaveFile.Payload(One()))), []).All<Building>().Single().Component.Type);
}
