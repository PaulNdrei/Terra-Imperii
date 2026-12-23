using Terra.Sim.Core;
using Terra.Sim.Saves;

namespace Terra.Net.Sharing;

/// <summary>The city on its way to a guest is a normal save.</summary>
internal static class CityFile
{
    public static byte[] Write(World world, string version) =>
        SaveFile.Write(world, new SaveHeader { Version = version, City = 1, Speed = 1 }, []);
}
