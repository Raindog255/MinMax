using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Infrastructure;
using MinMax.Service;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Workout");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:Workout is required.");
}

builder.Services.AddWorkoutData(connectionString);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Home / LAN phone access: open CORS by default (Bearer auth, no cookies).
// Optional Service:Cors:AllowedOrigins (string array) tightens to listed origins.
var corsOrigins = builder.Configuration.GetSection("Service:Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader().AllowAnyMethod();
        if (corsOrigins.Length > 0)
        {
            policy.WithOrigins(corsOrigins);
        }
        else
        {
            policy.AllowAnyOrigin();
        }
    });
});

var app = builder.Build();
var apiKey = app.Configuration["Service:ApiKey"];

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/health")
        || path.StartsWithSegments("/swagger")
        || path.Equals("/invites/redeem", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }

    var authorization = context.Request.Headers.Authorization.ToString();
    if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    var token = authorization["Bearer ".Length..].Trim();
    if (string.IsNullOrWhiteSpace(token))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    // Shared household API key remains the local Luke path.
    if (!string.IsNullOrWhiteSpace(apiKey)
        && string.Equals(token, apiKey, StringComparison.Ordinal))
    {
        context.Items[AuthPrincipal.HttpContextItemKey] = new AuthPrincipal
        {
            Kind = AuthKinds.ApiKey,
            DisplayName = "Local admin"
        };
        await next();
        return;
    }

    var db = context.RequestServices.GetRequiredService<WorkoutDbContext>();
    var hash = AuthTokens.HashToken(token);
    var user = await db.Users.FirstOrDefaultAsync(item => item.AccessTokenHash == hash && item.IsActive);
    if (user is null)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    user.LastSeenAt = DateTimeOffset.UtcNow;
    await db.SaveChangesAsync();

    context.Items[AuthPrincipal.HttpContextItemKey] = new AuthPrincipal
    {
        Kind = AuthKinds.User,
        UserId = user.Id,
        DisplayName = user.DisplayName
    };

    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/preferences", () => Results.Ok(new { weightUnit = MinMax.Application.Preferences.DefaultWeightUnit }));
ExerciseEndpoints.Map(app);
MuscleGroupEndpoints.Map(app);
RegimenEndpoints.Map(app);
SessionEndpoints.Map(app);
ProgressEndpoints.Map(app);
SettingsEndpoints.Map(app);
InviteEndpoints.Map(app);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorkoutDbContext>();
    // The API tests run on an in-memory store, which has no migrations.
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
}

app.Run();

public partial class Program;
