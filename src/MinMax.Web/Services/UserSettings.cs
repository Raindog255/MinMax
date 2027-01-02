using MinMax.Application;
using MinMax.Application.Contracts;

namespace MinMax.Web.Services;

/// <summary>App settings, loaded once and shared so every screen shows the same unit.</summary>
public sealed class UserSettings
{
    private readonly ApiClient _api;

    public UserSettings(ApiClient api)
    {
        _api = api;
    }

    public AppSettingsDto Current { get; private set; } = new(
        Preferences.DefaultWeightUnit,
        Preferences.DefaultRestEndCue,
        Preferences.DefaultFlatBlankMode);

    public bool Loaded { get; private set; }

    public string Unit => Current.WeightUnit;

    public string DistanceUnit => Current.DistanceUnit;

    public async Task EnsureLoadedAsync()
    {
        if (!Loaded)
        {
            Set(await _api.GetSettingsAsync());
        }
    }

    public async Task UpdateAsync(AppSettingsDto next) =>
        Set(await _api.UpdateSettingsAsync(new UpdateAppSettingsRequest(
            next.WeightUnit,
            next.RestEndCue,
            next.FlatBlankModeEnabled,
            next.DistanceUnit)));

    private void Set(AppSettingsDto? value)
    {
        if (value is not null)
        {
            Current = value;
            Loaded = true;
        }
    }
}
