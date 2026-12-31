using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;

namespace MinMax.Tests;

/// <summary>The real API, sign-in included, on an in-memory store of its own.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>
{
    private const string HouseholdKey = "test-household-key";
    private readonly string _store = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Service:ApiKey", HouseholdKey);
        builder.UseSetting("ConnectionStrings:Workout", "Host=unused");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<WorkoutDbContext>>();
            services.AddDbContext<WorkoutDbContext>(options => options.UseInMemoryDatabase(_store));
        });
    }

    public async Task<HttpClient> HouseholdAsync()
    {
        await WithDbAsync(db => db.Database.EnsureCreatedAsync());
        return ClientFor(HouseholdKey);
    }

    /// <summary>Joins through a real invite, as a sibling would.</summary>
    public async Task<HttpClient> JoinAsync(HttpClient inviter, string name)
    {
        var invite = await Read<InviteDto>(await inviter.PostAsJsonAsync("/invites", new CreateInviteRequest(null, null)));
        var joined = await Read<RedeemInviteResponse>(
            await CreateClient().PostAsJsonAsync("/invites/redeem", new RedeemInviteRequest(invite.Code, name)));
        return ClientFor(joined.AccessToken);
    }

    public async Task WithDbAsync(Func<WorkoutDbContext, Task> use)
    {
        using var scope = Services.CreateScope();
        await use(scope.ServiceProvider.GetRequiredService<WorkoutDbContext>());
    }

    public static async Task<T> Read<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private HttpClient ClientFor(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
