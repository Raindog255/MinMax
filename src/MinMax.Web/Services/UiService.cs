using Microsoft.JSInterop;

namespace MinMax.Web.Services;

public sealed class UiService
{
    private readonly IJSRuntime _js;

    public UiService(IJSRuntime js)
    {
        _js = js;
    }

    public ValueTask OpenDialogAsync(string id) => _js.InvokeVoidAsync("minmaxUi.openDialog", id);

    public ValueTask CloseDialogAsync(string id) => _js.InvokeVoidAsync("minmaxUi.closeDialog", id);

    public ValueTask FocusAsync(string id, bool scroll = true) => _js.InvokeVoidAsync("minmaxUi.focus", id, scroll);

    public ValueTask<bool> CopyAsync(string text) => _js.InvokeAsync<bool>("minmaxUi.copy", text);

    public ValueTask<string?> LoadAsync(string key) => _js.InvokeAsync<string?>("minmaxUi.load", key);

    public ValueTask StoreAsync(string key, string? value) => _js.InvokeVoidAsync("minmaxUi.store", key, value);
}
