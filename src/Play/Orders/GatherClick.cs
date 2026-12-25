using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Terra.Sim.Buildings;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>A click on a bush, on high grass or on small stones.</summary>
internal static class GatherClick
{
    // The things of one group stand nearer than this.
    private const long Group = 15_000;

    /// <summary>The answers that send somebody.</summary>
    public static IEnumerable<string> Answers => Enum.GetValues<WildType>().Select(type => $"order.gather.{type}")
        .Concat(Enum.GetValues<WildType>().Where(type => IsForSites(WildKinds.Of(type).Good)).Select(type => $"order.gather.{type}.site"));

    /// <summary>The answers that send nobody.</summary>
    public static IEnumerable<string> Refusals => Enum.GetValues<WildType>().Where(type => WildKinds.Of(type).Comes != Regrowth.Never)
        .Select(type => $"order.gather.{type}.empty").Append("order.gather.full");

    /// <summary>The nearest person takes this one, and the others take one each beside it. The words say where the goods go.</summary>
    public static Response At(World world, IReadOnlyList<int> people, Entity source)
    {
        var wild = world.Get<Wild>(source);
        if (WildRules.Left(wild, world.Now) == 0)
        {
            return Response.No($"order.gather.{wild.Type}.empty");
        }
        var at = world.Get<Position>(source);
        if (WildWords.PlaceFor(world, wild.Kind.Good, at) is not { } into)
        {
            return Response.No("order.gather.full");
        }
        long Far(Entity thing)
        {
            var place = world.Get<Position>(thing);
            long dx = place.X - at.X;
            long dz = place.Z - at.Z;
            return (dx * dx) + (dz * dz);
        }
        var sources = world.All<Wild>()
            .Where(item => item.Component.Kind.Good == wild.Kind.Good && WildRules.Left(item.Component, world.Now) > 0 && Far(item.Entity) < Group * Group)
            .Select(item => item.Entity).OrderBy(Far).ThenBy(item => item.Id).Take(people.Count).ToArray();
        return new(
            Answer.Carry,
            $"order.gather.{wild.Type}{(world.Has<Site>(into) ? ".site" : "")}",
            [.. people.Take(sources.Length).Select((id, i) => new Send(id, new(ErrandKind.Gather, sources[i].Id)))]);
    }

    private static bool IsForSites(Good good) => good is Good.Straw or Good.Stone;
}
