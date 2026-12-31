using System.Globalization;
using System.Text.RegularExpressions;

namespace MinMax.Application;

public static partial class RegimenNaming
{
    /// <summary>
    /// Next free name for a copied day: "Push A" → "Push B", "Day 1" → "Day 2", anything else → "Legs 2".
    /// </summary>
    public static string CopyName(string name, IEnumerable<string> taken)
    {
        var used = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);

        if (LetterSuffix().Match(name) is { Success: true } letter)
        {
            for (var c = (char)(letter.Groups[2].Value[0] + 1); c <= 'Z'; c++)
            {
                var candidate = letter.Groups[1].Value + c;
                if (!used.Contains(candidate))
                {
                    return candidate;
                }
            }
        }

        var stem = name.TrimEnd() + " ";
        var next = 2;
        if (NumberSuffix().Match(name) is { Success: true } number)
        {
            stem = number.Groups[1].Value;
            next = int.Parse(number.Groups[2].Value, CultureInfo.InvariantCulture) + 1;
        }

        while (used.Contains(stem + next.ToString(CultureInfo.InvariantCulture)))
        {
            next++;
        }

        return stem + next.ToString(CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"^(.*\s)([A-Y])$")]
    private static partial Regex LetterSuffix();

    [GeneratedRegex(@"^(.*\s)(\d{1,4})$")]
    private static partial Regex NumberSuffix();
}
