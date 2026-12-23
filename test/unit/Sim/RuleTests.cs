using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Terra.Sim.Tests;

// Fractions can round in another way on another computer. Then two players see different worlds.
public sealed partial class RuleTests
{
    [GeneratedRegex(@"\b(float|double|decimal|DateTime|Stopwatch|HashSet|GetHashCode|System\.Random|new Random)\b")]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"//.*$")]
    private static partial Regex Comment();

    private static string SimFolder([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../src/Sim"));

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
