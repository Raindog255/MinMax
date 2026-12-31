using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using MinMax.Application;
using MinMax.Web;
using MinMax.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Singleton, not scoped: IHttpClientFactory builds message handlers in their own scope, so a scoped
// session would give the auth handler a separate copy that never sees a redeemed user token.
builder.Services.AddSingleton(sp =>
{
    var session = new AuthSession();
    session.UseApiKey(sp.GetRequiredService<IConfiguration>()["Api:Key"]);
    return session;
});
builder.Services.AddScoped<ApiAuthorizationMessageHandler>();
builder.Services.AddScoped<WorkoutDeviceService>();
builder.Services.AddScoped<PwaInstallService>();
builder.Services.AddScoped<ChartService>();
builder.Services.AddScoped<UiService>();
builder.Services.AddScoped<UserSettings>();
builder.Services.AddHttpClient<ApiClient>((sp, client) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var configured = config["Api:BaseUrl"] ?? "http://localhost:5080/";
    client.BaseAddress = new Uri(ApiBaseUrlResolver.Resolve(configured, builder.HostEnvironment.BaseAddress));
    client.Timeout = TimeSpan.FromSeconds(15);
}).AddHttpMessageHandler<ApiAuthorizationMessageHandler>();

var host = builder.Build();

// Restore a joined user's token before the first page loads, so no request goes out as someone else.
try
{
    var stored = await host.Services.GetRequiredService<IJSRuntime>()
        .InvokeAsync<string?>("localStorage.getItem", AuthSession.UserTokenStorageKey);
    if (!string.IsNullOrWhiteSpace(stored))
    {
        host.Services.GetRequiredService<AuthSession>().UseUserToken(stored);
    }
}
catch (JSException)
{
    // Storage blocked: stay on the household key.
}

await host.RunAsync();
