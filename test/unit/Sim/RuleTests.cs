using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Terra.Sim.Tests;

// Fractions can round in another way on another computer. Then two players see different worlds.
public sealed partial class RuleTests
{
    [GeneratedRegex(
        @"\b(float|double|decimal|Half|DateTime|Stopwatch|TickCount\d*|HashSet|(?<!override int )GetHashCode|HashCode|Guid|MathF|System\.Random|new Random|Random\.Shared)\b"
        + @"|\bMath\.(?!(Abs|Min|Max|Clamp|Sign|DivRem|BigMul)\b)|\d\.\d|\b\d+[fdm]\b")]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"//.*$")]
    private static partial Regex Comment();

    private static string SimFolder([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../src/Sim"));

    [Theory]
    [InlineData("var x = (int)(Math.Sin(angle) * 1000);")]
    [InlineData("var y = (int)(n * 0.7);")]
    [InlineData("var z = 3f;")]
    [InlineData("var n = Random.Shared.Next();")]
    [InlineData("var n = name.GetHashCode();")]
    public void The_check_sees_a_hidden_fraction_or_a_foreign_random_number(string line) => Assert.Matches(Forbidden(), line);

    [Theory]
    [InlineData("var x = Math.Max(0xF, world.Random.Next(3));")]
    [InlineData("var part = list[1..2];")]
    [InlineData("public override int GetHashCode() => 1;")]
    public void The_check_accepts_whole_numbers(string line) => Assert.DoesNotMatch(Forbidden(), line);

    [Fact]
    public void The_rules_use_nothing_that_can_differ_between_computers()
    {
        var bad = Directory.EnumerateFiles(SimFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, index, line)))
            .Where(item => Forbidden().IsMatch(Comment().Replace(item.line, "")))
            .Select(item => $"{item.file}:{item.index + 1}: {item.line.Trim()}");
        Assert.Empty(bad);
    }
}
