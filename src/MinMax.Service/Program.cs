using Microsoft.EntityFrameworkCore;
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
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowAnyOrigin());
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
    if (context.Request.Path.StartsWithSegments("/health")
        || context.Request.Path.StartsWithSegments("/swagger"))
    {
        await next();
        return;
    }

    if (string.IsNullOrWhiteSpace(apiKey)
        || context.Request.Headers.Authorization != $"Bearer {apiKey}")
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/preferences", () => Results.Ok(new { weightUnit = MinMax.Application.Preferences.DefaultWeightUnit }));
ExerciseEndpoints.Map(app);
RegimenEndpoints.Map(app);
SessionEndpoints.Map(app);
SettingsEndpoints.Map(app);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorkoutDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
