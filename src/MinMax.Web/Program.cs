using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MinMax.Web;
using MinMax.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var session = new AuthSession();
    session.UseApiKey(config["Api:Key"]);
    return session;
});
builder.Services.AddScoped<ApiAuthorizationMessageHandler>();
builder.Services.AddScoped<WorkoutDeviceService>();
builder.Services.AddScoped<PwaInstallService>();
builder.Services.AddScoped<ChartService>();
builder.Services.AddHttpClient<ApiClient>((sp, client) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var baseUrl = config["Api:BaseUrl"] ?? "http://localhost:5080/";
    client.BaseAddress = new Uri(baseUrl);
}).AddHttpMessageHandler<ApiAuthorizationMessageHandler>();

await builder.Build().RunAsync();
