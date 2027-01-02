using Microsoft.JSInterop;

namespace MinMax.Web.Services;

public sealed class ChartService
{
    private readonly IJSRuntime _js;

    public ChartService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task RenderAsync(string canvasId, ChartSpec spec) =>
        await _js.InvokeVoidAsync("minmaxCharts.render", canvasId, spec);

    public async Task DestroyAllAsync() =>
        await _js.InvokeVoidAsync("minmaxCharts.destroyAll");
}

/// <param name="Type">"line" or "bar".</param>
/// <param name="Clock">Values are seconds, shown as "1:30".</param>
public sealed record ChartSpec(
    string Type,
    IReadOnlyList<string> Labels,
    IReadOnlyList<ChartSeries> Series,
    string? Unit = null,
    bool Stacked = false,
    bool Clock = false);

/// <param name="Color">CSS custom property that holds the colour, so charts follow light and dark.</param>
/// <param name="Quiet">Draws a thin dashed line for supporting data.</param>
/// <param name="Notes">Extra text per point, shown after its value in the tooltip.</param>
public sealed record ChartSeries(
    string Label,
    IReadOnlyList<decimal?> Data,
    string Color,
    bool Quiet = false,
    IReadOnlyList<string>? Notes = null);
