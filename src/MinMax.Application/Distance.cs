using System.Globalization;
using System.Text.RegularExpressions;

namespace MinMax.Application;

/// <summary>Distances are stored in meters and shown in the unit from Settings, so switching units converts them.</summary>
public static partial class Distance
{
    public const string Miles = "mi";
    public const string Kilometers = "km";
    public const decimal MaxMeters = 1_000_000m;

    private static decimal MetersPer(string unit) => unit == Kilometers ? 1000m : 1609.344m;

    public static decimal? FromMeters(decimal? meters, string unit) =>
        meters is decimal value ? decimal.Round(value / MetersPer(unit), 2) : null;

    public static decimal? ToMeters(decimal? value, string unit) =>
        value is decimal number ? decimal.Round(number * MetersPer(unit), 2) : null;

    /// <summary>"5.2 mi", or blank when there is none.</summary>
    public static string Text(decimal? meters, string unit) =>
        meters is > 0 ? $"{PrescriptionText.Number(FromMeters(meters, unit))} {unit}" : string.Empty;

    /// <summary>Accepts a number in <paramref name="unit"/>, or one that names its own: "5", "5 km", "400 m".</summary>
    public static bool TryParse(string? text, string unit, out decimal? meters)
    {
        meters = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var match = Pattern().Match(text);
        if (!match.Success)
        {
            return false;
        }

        var number = decimal.Parse(match.Groups["n"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        var named = match.Groups["unit"].Value.ToLowerInvariant();
        var parsed = named == "m" ? decimal.Round(number, 2) : ToMeters(number, named.Length > 0 ? named : unit);
        if (parsed is not > 0 || parsed > MaxMeters)
        {
            return false;
        }

        meters = parsed;
        return true;
    }

    /// <summary>Distance per hour in <paramref name="unit"/>, or null without both a distance and a time.</summary>
    public static decimal? Speed(decimal? meters, int? seconds, string unit) =>
        meters is > 0 && seconds is > 0 ? decimal.Round(meters.Value / MetersPer(unit) * 3600 / seconds.Value, 1) : null;

    /// <summary>Time per mile or kilometer, such as "9:40 /mi".</summary>
    public static string Pace(decimal? meters, int? seconds, string unit) =>
        meters is > 0 && seconds is > 0
            ? $"{PrescriptionText.Duration((int)Math.Round(seconds.Value * MetersPer(unit) / meters.Value))} /{unit}"
            : string.Empty;

    /// <summary>Both forms, since riders think in speed and runners in pace: "15.6 mph, 3:51 /mi".</summary>
    public static string SpeedAndPace(decimal? meters, int? seconds, string unit) =>
        Speed(meters, seconds, unit) is decimal speed
            ? $"{PrescriptionText.Number(speed)} {SpeedUnit(unit)}, {Pace(meters, seconds, unit)}"
            : string.Empty;

    public static string SpeedUnit(string unit) => unit == Kilometers ? "km/h" : "mph";

    [GeneratedRegex(@"^\s*(?<n>\d{1,7}(?:[.,]\d+)?)\s*(?<unit>mi|km|m)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();
}
