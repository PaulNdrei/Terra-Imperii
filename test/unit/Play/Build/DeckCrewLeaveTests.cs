using System.Numerics;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class DeckCrewLeaveTests
{
    private const float Tick = 0.05f;

    private static DeckCrew Crew(bool isDown, int seconds)
    {
        var crew = new DeckCrew(new(new(BuildingType.Footbridge, 10, 10, 1) { Length = 8 }), isDown);
        for (var i = 1; i <= 4; i++)
        {
            crew.Join(i, new(0.4f * i, -0.5f));
        }
        crew.Pass(seconds);
        return crew;
    }

    // Runs until nobody is there, and proves that no person and no thing jumps.
    private static void Empty(DeckCrew crew, float most)
    {
        var passed = 0f;
        var feet = crew.People.ToDictionary(person => person, person => crew.At(person).Feet);
        var things = crew.Items.ToDictionary(item => item, crew.PoseOf);
        while (crew.People.Count > 0)
        {
            crew.Pass(0, Tick);
            passed += Tick;
            Assert.True(passed < most, $"{crew.People.Count} people are still there after {most} seconds");
            foreach (var person in crew.People)
            {
                Assert.InRange(Vector2.Distance(feet[person], crew.At(person).Feet), 0, 3.2f * Tick);
                feet[person] = crew.At(person).Feet;
            }
            foreach (var item in crew.Items)
            {
                if (things[item] is { } last && crew.PoseOf(item) is { } next)
                {
                    Assert.True(Vector3.Distance(last.Tail, next.Tail) < 8 * Tick && Vector3.Distance(last.Front, next.Front) < 14 * Tick, $"{item} jumps from {last} to {next}");
                }
                things[item] = crew.PoseOf(item);
            }
        }
        Assert.DoesNotContain(crew.Items, crew.IsMoving);
    }

    public static TheoryData<bool, int> Moments()
    {
        var all = new TheoryData<bool, int>();
        for (var second = 1; second < 100; second += 7)
        {
            all.Add(false, second);
            all.Add(true, second);
        }
        return all;
    }

    [Theory]
    [MemberData(nameof(Moments))]
    public void When_the_site_goes_away_everybody_puts_the_own_piece_back_and_walks_to_the_bank(bool isDown, int seconds)
    {
        var crew = Crew(isDown, seconds);
        crew.Abandon();
        Empty(crew, 30);
    }

    [Theory]
    [MemberData(nameof(Moments))]
    public void Nobody_waits_for_ever_for_the_piece_of_a_person_who_is_gone(bool isDown, int seconds)
    {
        var crew = Crew(isDown, seconds);
        crew.Drop(2);
        foreach (var person in crew.People)
        {
            crew.Leave(person);
        }
        Empty(crew, 60);
        crew.Join(9, new(0, 0));
        Assert.InRange(crew.SecondsLeft(), 0, 600);
        crew.Pass(crew.SecondsLeft() + 1);
        Assert.True(crew.IsDone);
    }
}
