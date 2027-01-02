using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class SettingsEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/settings", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var settings = await EnsureDefaultsAsync(db, cancellationToken);
            return Results.Ok(ToDto(settings));
        });

        app.MapPut("/settings", async (UpdateAppSettingsRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var settings = await EnsureDefaultsAsync(db, cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.WeightUnit))
            {
                var unit = request.WeightUnit.Trim().ToLowerInvariant();
                if (unit is not ("lb" or "kg"))
                {
                    return Results.BadRequest(new { error = "WeightUnit must be lb or kg." });
                }

                settings[Preferences.SettingWeightUnit].Value = unit;
            }

            if (!string.IsNullOrWhiteSpace(request.DistanceUnit))
            {
                var unit = request.DistanceUnit.Trim().ToLowerInvariant();
                if (unit is not (Distance.Miles or Distance.Kilometers))
                {
                    return Results.BadRequest(new { error = "DistanceUnit must be mi or km." });
                }

                settings[Preferences.SettingDistanceUnit].Value = unit;
            }

            if (!string.IsNullOrWhiteSpace(request.RestEndCue))
            {
                var cue = request.RestEndCue.Trim().ToLowerInvariant();
                if (!RestEndCueModes.All.Contains(cue))
                {
                    return Results.BadRequest(new { error = "RestEndCue must be vibrate, sound, both, or silent." });
                }

                settings[Preferences.SettingRestEndCue].Value = cue;
            }

            if (request.FlatBlankModeEnabled is not null)
            {
                settings[Preferences.SettingFlatBlankMode].Value = request.FlatBlankModeEnabled.Value ? "true" : "false";
            }

            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToDto(settings));
        });
    }

    private static async Task<Dictionary<string, AppSetting>> EnsureDefaultsAsync(
        WorkoutDbContext db,
        CancellationToken cancellationToken)
    {
        var settings = await db.AppSettings.ToDictionaryAsync(item => item.Key, cancellationToken);

        async Task Ensure(string key, string value)
        {
            if (settings.ContainsKey(key))
            {
                return;
            }

            var entity = new AppSetting { Key = key, Value = value };
            db.AppSettings.Add(entity);
            settings[key] = entity;
            await db.SaveChangesAsync(cancellationToken);
        }

        await Ensure(Preferences.SettingWeightUnit, Preferences.DefaultWeightUnit);
        await Ensure(Preferences.SettingDistanceUnit, Preferences.DefaultDistanceUnit);
        await Ensure(Preferences.SettingRestEndCue, Preferences.DefaultRestEndCue);
        await Ensure(Preferences.SettingFlatBlankMode, Preferences.DefaultFlatBlankMode ? "true" : "false");
        return settings;
    }

    private static AppSettingsDto ToDto(IReadOnlyDictionary<string, AppSetting> settings) =>
        new(
            settings.TryGetValue(Preferences.SettingWeightUnit, out var unit)
                ? unit.Value
                : Preferences.DefaultWeightUnit,
            settings.TryGetValue(Preferences.SettingRestEndCue, out var cue)
                ? cue.Value
                : Preferences.DefaultRestEndCue,
            settings.TryGetValue(Preferences.SettingFlatBlankMode, out var flat)
                && !string.Equals(flat.Value, "false", StringComparison.OrdinalIgnoreCase),
            settings.TryGetValue(Preferences.SettingDistanceUnit, out var distance)
                ? distance.Value
                : Preferences.DefaultDistanceUnit);
}
