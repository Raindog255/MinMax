using Microsoft.JSInterop;

namespace MinMax.Web.Services;

public sealed class WorkoutDeviceService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private DotNetObjectReference<WorkoutDeviceService>? _self;
    private Func<bool, Task>? _onFlatChanged;

    public WorkoutDeviceService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<bool> RequestWakeLockAsync()
    {
        var result = await _js.InvokeAsync<JsResult>("minmaxRunner.requestWakeLock");
        return result.Ok;
    }

    public Task ReleaseWakeLockAsync() =>
        _js.InvokeVoidAsync("minmaxRunner.releaseWakeLock").AsTask();

    public Task EnterFullscreenAsync(string? elementId = null) =>
        _js.InvokeVoidAsync("minmaxRunner.enterFullscreen", elementId).AsTask();

    public Task ExitFullscreenAsync() =>
        _js.InvokeVoidAsync("minmaxRunner.exitFullscreen").AsTask();

    public async Task StartFlatDetectionAsync(Func<bool, Task> onFlatChanged)
    {
        _onFlatChanged = onFlatChanged;
        _self ??= DotNetObjectReference.Create(this);
        await _js.InvokeVoidAsync("minmaxRunner.startFlatDetection", _self);
    }

    public Task StopFlatDetectionAsync() =>
        _js.InvokeVoidAsync("minmaxRunner.stopFlatDetection").AsTask();

    public Task ResetFlatAsync() =>
        _js.InvokeVoidAsync("minmaxRunner.resetFlat").AsTask();

    public Task<DeviceCapabilities> GetCapabilitiesAsync() =>
        _js.InvokeAsync<DeviceCapabilities>("minmaxRunner.capabilities").AsTask();

    public Task RestEndCueAsync(string mode) =>
        _js.InvokeVoidAsync("minmaxRunner.restEndCue", mode).AsTask();

    public Task SetBlankModeAsync(bool enabled) =>
        _js.InvokeVoidAsync("minmaxRunner.setBlankMode", enabled).AsTask();

    public Task SetWorkoutActiveAsync(bool active) =>
        _js.InvokeVoidAsync("minmaxRunner.setWorkoutActive", active).AsTask();

    public Task PersistSessionIdAsync(Guid? id) =>
        _js.InvokeVoidAsync("minmaxRunner.persistSessionId", id?.ToString()).AsTask();

    public Task<string?> LoadSessionIdAsync() =>
        _js.InvokeAsync<string?>("minmaxRunner.loadSessionId").AsTask();

    [JSInvokable]
    public Task OnFlatChanged(bool isFlat) =>
        _onFlatChanged?.Invoke(isFlat) ?? Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        try
        {
            await StopFlatDetectionAsync();
            await ReleaseWakeLockAsync();
            await SetBlankModeAsync(false);
            await SetWorkoutActiveAsync(false);
            await ExitFullscreenAsync();
        }
        catch
        {
            // Best-effort cleanup when navigating away.
        }

        _self?.Dispose();
    }

    private sealed class JsResult
    {
        public bool Ok { get; set; }
        public string? Reason { get; set; }
    }
}

/// <param name="Motion">"granted", "prompt", "denied", or "none" if the device can't sense it.</param>
public sealed record DeviceCapabilities(
    bool SecureContext,
    bool WakeLock,
    bool Vibrate,
    string Motion,
    bool Fullscreen);
