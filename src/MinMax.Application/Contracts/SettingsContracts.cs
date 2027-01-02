namespace MinMax.Application.Contracts;

public static class RestEndCueModes
{
    public const string Vibrate = "vibrate";
    public const string Sound = "sound";
    public const string Both = "both";
    public const string Silent = "silent";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Vibrate,
        Sound,
        Both,
        Silent
    };
}

public sealed record AppSettingsDto(
    string WeightUnit,
    string RestEndCue,
    bool FlatBlankModeEnabled,
    string DistanceUnit = Preferences.DefaultDistanceUnit);

public sealed record UpdateAppSettingsRequest(
    string? WeightUnit,
    string? RestEndCue,
    bool? FlatBlankModeEnabled,
    string? DistanceUnit = null);
