using Microsoft.JSInterop;

namespace MinMax.Web.Services;

public sealed class PwaInstallService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private DotNetObjectReference<PwaInstallService>? _self;
    private Func<bool, Task>? _onChanged;

    public PwaInstallService(IJSRuntime js)
    {
        _js = js;
    }

    public bool CanInstall { get; private set; }

    public bool IsStandalone { get; private set; }

    public async Task InitializeAsync(Func<bool, Task>? onChanged = null)
    {
        _onChanged = onChanged;
        _self ??= DotNetObjectReference.Create(this);
        var result = await _js.InvokeAsync<SubscribeResult>("minmaxPwa.subscribe", _self);
        CanInstall = result.CanInstall;
        IsStandalone = result.Standalone;
    }

    public async Task<bool> PromptAsync()
    {
        var result = await _js.InvokeAsync<PromptResult>("minmaxPwa.promptInstall");
        CanInstall = false;
        return result.Ok;
    }

    [JSInvokable]
    public async Task OnInstallAvailabilityChanged(bool canInstall)
    {
        CanInstall = canInstall && !IsStandalone;
        if (_onChanged is not null)
        {
            await _onChanged(CanInstall);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("minmaxPwa.unsubscribe");
        }
        catch
        {
            // ignore
        }

        _self?.Dispose();
    }

    private sealed class SubscribeResult
    {
        public bool Ok { get; set; }
        public bool CanInstall { get; set; }
        public bool Standalone { get; set; }
    }

    private sealed class PromptResult
    {
        public bool Ok { get; set; }
        public string? Reason { get; set; }
        public string? Outcome { get; set; }
    }
}
