using System.Globalization;
using System.Text.RegularExpressions;

namespace MinMax.Application;

/// <summary>Reads and writes the short notation used in the designer and runner: "8-12", "1:30", "2m".</summary>
public static partial class PrescriptionText
{
    public const int MaxReps = 999;
    public const int MaxRestSeconds = 3600;

    public static string Number(decimal? value) =>
        value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    public static string Reps(int? reps, int? min, int? max) => (reps, min, max) switch
    {
        (_, int lo, int hi) when lo == hi => $"{lo}",
        (_, int lo, int hi) => $"{lo}–{hi}",
        (_, int lo, null) => $"{lo}+",
        (_, null, int hi) => $"≤{hi}",
        (int exact, _, _) => $"{exact}",
        _ => string.Empty
    };

    /// <summary>Accepts "8", "8-12", "8–12", "8+" or blank.</summary>
    public static bool TryParseReps(string? text, out (int? Reps, int? Min, int? Max) result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var match = RepsPattern().Match(text);
        if (!match.Success)
        {
            return false;
        }

        var first = int.Parse(match.Groups["lo"].Value, CultureInfo.InvariantCulture);
        if (first is < 1 or > MaxReps)
        {
            return false;
        }

        if (match.Groups["plus"].Success)
        {
            result = (null, first, null);
            return true;
        }

        if (!match.Groups["hi"].Success)
        {
            result = (first, null, null);
            return true;
        }

        var second = int.Parse(match.Groups["hi"].Value, CultureInfo.InvariantCulture);
        if (second is < 1 or > MaxReps)
        {
            return false;
        }

        result = first == second
            ? (first, null, null)
            : (null, Math.Min(first, second), Math.Max(first, second));
        return true;
    }

    public static string Rest(int? seconds) =>
        seconds is int value ? $"{value / 60}:{value % 60:00}" : string.Empty;

    /// <summary>Accepts seconds ("90", "90s"), clock time ("1:30"), minutes ("2m", "1.5 min") or blank.</summary>
    public static bool TryParseRest(string? text, out int? seconds)
    {
        seconds = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var match = RestPattern().Match(text);
        if (!match.Success)
        {
            return false;
        }

        decimal total;
        if (match.Groups["sec"].Success)
        {
            total = int.Parse(match.Groups["min"].Value, CultureInfo.InvariantCulture) * 60
                + int.Parse(match.Groups["sec"].Value, CultureInfo.InvariantCulture);
        }
        else
        {
            total = decimal.Parse(match.Groups["n"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
            if (match.Groups["unit"].Value.StartsWith("m", StringComparison.OrdinalIgnoreCase))
            {
                total *= 60;
            }
        }

        if (total > MaxRestSeconds)
        {
            return false;
        }

        seconds = (int)Math.Round(total);
        return true;
    }

    /// <summary>Accepts either decimal separator, since phone keypads offer whichever matches their language.</summary>
    public static bool TryParseNumber(string? text, decimal min, decimal max, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!decimal.TryParse(
                text.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var parsed)
            || parsed < min
            || parsed > max)
        {
            return false;
        }

        value = decimal.Round(parsed, 2);
        return true;
    }

    [GeneratedRegex(@"^\s*(?<lo>\d{1,4})\s*(?:(?<plus>\+)|(?:-|–|—|to)\s*(?<hi>\d{1,4}))?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex RepsPattern();

    [GeneratedRegex(@"^\s*(?:(?<min>\d{1,2}):(?<sec>[0-5]\d)|(?<n>\d{1,4}(?:[.,]\d+)?)\s*(?<unit>s|sec|secs|m|min|mins)?)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex RestPattern();
}
