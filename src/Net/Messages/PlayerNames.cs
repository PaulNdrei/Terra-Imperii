using System.Globalization;
using System.Text;

namespace Terra.Net.Messages;

/// <summary>The names of the players. They come from other computers, and each screen shows them.</summary>
public static class PlayerNames
{
    public const int MostLetters = 20;

    /// <summary>A name with normal letters only, and never empty.</summary>
    public static string Clean(string name)
    {
        var text = new StringBuilder();
        foreach (var rune in name.EnumerateRunes())
        {
            var isGood = Rune.IsLetterOrDigit(rune) || Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark || "-_'.".Contains((char)Math.Min(rune.Value, char.MaxValue));
            text.Append(isGood ? rune.ToString() : " ");
        }
        var words = string.Join(' ', text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var letters = new StringInfo(words);
        var short_ = letters.LengthInTextElements > MostLetters ? letters.SubstringByTextElements(0, MostLetters).Trim() : words;

        // One letter can carry very many marks, and they would cover the screen.
        return Encoding.UTF8.GetByteCount(short_) is 0 or > MessageFormat.MostNameBytes ? "?" : short_;
    }

    /// <summary>Another name when somebody already has it, such as "Livia 2".</summary>
    internal static string Free(string name, IReadOnlyCollection<string> used)
    {
        var free = name;
        for (var number = 2; used.Contains(free); number++)
        {
            free = $"{(name.Length > MostLetters - 2 ? name[..(MostLetters - 2)].Trim() : name)} {number}";
        }
        return free;
    }
}
