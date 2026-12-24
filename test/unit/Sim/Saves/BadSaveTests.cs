using System.IO.Compression;
using System.Text;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Saves;

/// <summary>Files that somebody made to stop the game. Each one has a correct checksum.</summary>
public sealed class BadSaveTests : IDisposable
{
    private readonly MemoryStream _bytes = new();

    public void Dispose() => _bytes.Dispose();

    private BadSaveTests Numbers(params long[] values)
    {
        foreach (var value in values)
        {
            var rest = (ulong)((value << 1) ^ (value >> 63));
            for (; rest > 127; rest >>= 7)
            {
                _bytes.WriteByte((byte)(rest | 128));
            }
            _bytes.WriteByte((byte)rest);
        }
        return this;
    }

    private BadSaveTests Text(string text)
    {
        Numbers(text.Length);
        _bytes.Write(Encoding.ASCII.GetBytes(text));
        return this;
    }

    // The time, the next entity, the random numbers, one store with one component of the entity 1, and a new kind.
    private BadSaveTests Start(string kind = "Terra.Sim.Core.Position") => Numbers(0, 9, 1, 1, 1, 1, 1).Text(kind);

    // It gives the problem and the memory that the reader took.
    private long Refuses(int most = 100_000)
    {
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.SmallestSize, true))
        {
            stream.Write(_bytes.ToArray());
        }
        var file = SaveFile.Pack(new SaveHeader { Format = 1 }, [], packed.ToArray());
        Assert.InRange(file.Length, 0, most);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveFile.Read(file, [])).Problem);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    [Fact]
    public void A_list_of_lists_does_not_end_the_stack()
    {
        // One field: a list of lists. Each list has one list.
        Start().Numbers(1).Text("X").Numbers((long)Form.List, (long)Form.List);
        for (var i = 0; i < 1_000_000; i++)
        {
            _bytes.WriteByte(2);
        }
        Refuses();
    }

    [Fact]
    public void A_record_in_a_record_has_an_end()
    {
        // The first kind has one field with a thing, and each thing is of the first kind.
        Start().Numbers(1).Text("X").Numbers((long)Form.Thing);
        for (var i = 0; i < 1_000_000; i++)
        {
            _bytes.WriteByte(2);
        }
        Refuses();
    }

    [Theory]
    [InlineData((int)Form.Numbers)]
    [InlineData((int)Form.Text)]
    [InlineData((int)Form.List)]
    [InlineData((int)Form.Amounts)]
    public void A_small_file_cannot_ask_for_all_the_memory(int form)
    {
        Start().Numbers(1).Text("X").Numbers(form);
        Numbers(form switch
        {
            (int)Form.List => [(long)Form.Number, int.MaxValue],
            (int)Form.Text => [1, int.MaxValue],
            (int)Form.Amounts => [2, 1, 'A', 0, int.MaxValue],
            _ => [int.MaxValue],
        });
        Assert.InRange(Refuses(), 0, 1_000_000);
    }

    // Each pair takes two bytes in the file and none in the memory. So only its number can stop it.
    [Fact]
    public void The_names_at_the_end_have_a_limit()
    {
        // One empty store list, and then the enum "A" with no values, again and again.
        Numbers(0, 9, 1, 0);
        _bytes.WriteByte(1);
        Numbers(1).Text("A").Numbers(0);
        for (var i = 0; i < 1_000; i++)
        {
            _bytes.WriteByte(1);
            Numbers(1);
        }
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.Fastest, true))
        {
            stream.Write(_bytes.ToArray());
        }
        Assert.Throws<InvalidDataException>(() => SavedWorld.Of(packed.ToArray()));
    }

    [Fact]
    public void A_file_that_grows_when_it_opens_stops_at_the_limit()
    {
        // Millions of entities with an empty record take one byte in the file and a hundred in the memory.
        Numbers(0, WorldReader.MostEntities, 1, 1, int.MaxValue, 1, 1).Text("Terra.Sim.Orders.Controlled").Numbers(0);
        var pair = (byte[])[2, 2];
        for (var i = 0; i < 20_000_000; i++)
        {
            _bytes.Write(pair);
        }
        Assert.InRange(Refuses(), 0, WorldReader.MostMemory * 2);
    }

    [Fact]
    public void Entities_far_from_each_other_stop_at_the_limit_too()
    {
        // The world keeps the entities in parts. Here each one is alone in its part, so it takes much more memory.
        Numbers(0, WorldReader.MostEntities, 1, 1, int.MaxValue, 1, 1).Text("Terra.Sim.Orders.Controlled").Numbers(0);
        for (var i = 0; i < 1_000_000; i++)
        {
            Numbers(64, 1);
        }
        Assert.InRange(Refuses(), 0, WorldReader.MostMemory * 2);
    }

    [Theory]
    [InlineData(-1, 9, 1)]
    [InlineData(0, int.MaxValue, 1)]
    [InlineData(long.MaxValue, 9, 1)]
    [InlineData(0, 5_000_000_000, 1)]
    [InlineData(0, 9, -1)]
    [InlineData(0, 9, 9)]
    public void A_wrong_time_or_a_wrong_number_of_an_entity_is_damage(long now, long nextId, long entity)
    {
        Numbers(now, nextId, 1, 1, 1, entity, 1).Text("Terra.Sim.Core.Position").Numbers(2).Text("X").Numbers(0).Text("Z").Numbers(0, 5, 5);
        Refuses();
    }

    [Fact]
    public void The_same_bytes_with_good_numbers_open()
    {
        Numbers(0, 9, 1, 1, 1, 1, 1).Text("Terra.Sim.Core.Position").Numbers(2).Text("X").Numbers(0).Text("Z").Numbers(0, 5, 6);
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.Fastest, true))
        {
            stream.Write(_bytes.ToArray());
        }
        Assert.Equal(new Position(5, 6), SavedWorld.Of(packed.ToArray()).Build([]).All<Position>().Single().Component);
    }
}
