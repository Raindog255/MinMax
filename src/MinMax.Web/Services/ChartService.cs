using Microsoft.JSInterop;

namespace MinMax.Web.Services;

public sealed class ChartService : IAsyncDisposable
{
    private readonly IJSRuntime _js;

    public ChartService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task RenderLineAsync(
        string canvasId,
        IReadOnlyList<string> labels,
        IReadOnlyList<ChartDataset> datasets,
        string? yTitle = null,
        string? y2Title = null)
    {
        var payload = datasets.Select(item => new
        {
            label = item.Label,
            data = item.Data,
            borderColor = item.BorderColor,
            backgroundColor = item.BackgroundColor,
            tension = item.Tension,
            fill = item.Fill,
            yAxisID = item.YAxisId ?? "y",
            pointRadius = item.PointRadius
        }).ToArray();

        await _js.InvokeVoidAsync("minmaxCharts.renderLine", canvasId, labels, payload, yTitle, y2Title);
    }

    public Task DestroyAsync(string canvasId) =>
        _js.InvokeVoidAsync("minmaxCharts.destroy", canvasId).AsTask();

    public Task DestroyAllAsync() =>
        _js.InvokeVoidAsync("minmaxCharts.destroyAll").AsTask();

    public ValueTask DisposeAsync() => new(DestroyAllAsync());
}

public sealed record ChartDataset(
    string Label,
    IReadOnlyList<decimal?> Data,
    string BorderColor,
    string? BackgroundColor = null,
    double Tension = 0.25,
    bool Fill = false,
    string? YAxisId = null,
    double PointRadius = 3);
