using Microsoft.EntityFrameworkCore;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class ExerciseEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/exercises");

        group.MapGet("/", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Exercises
                .AsNoTracking()
                .OrderBy(item => item.Name)
                .Select(item => new ExerciseDto(
                    item.Id,
                    item.Name,
                    item.Notes,
                    item.DefaultRestSeconds,
                    item.MuscleGroup,
                    item.CreatedAt,
                    item.UpdatedAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(items);
        });

        group.MapGet("/{id:guid}", async (Guid id, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.Exercises.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            return item is null ? Results.NotFound() : Results.Ok(ToDto(item));
        });

        group.MapPost("/", async (CreateExerciseRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var now = DateTimeOffset.UtcNow;
            var entity = new Exercise
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Notes = TrimOrNull(request.Notes),
                DefaultRestSeconds = request.DefaultRestSeconds,
                MuscleGroup = TrimOrNull(request.MuscleGroup),
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Exercises.Add(entity);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/exercises/{entity.Id}", ToDto(entity));
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateExerciseRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var entity = await db.Exercises.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            entity.Name = request.Name.Trim();
            entity.Notes = TrimOrNull(request.Notes);
            entity.DefaultRestSeconds = request.DefaultRestSeconds;
            entity.MuscleGroup = TrimOrNull(request.MuscleGroup);
            entity.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToDto(entity));
        });

        group.MapDelete("/{id:guid}", async (Guid id, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Exercises.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            var inUse = await db.RegimenExercises.AnyAsync(x => x.ExerciseId == id, cancellationToken);
            if (inUse)
            {
                return Results.Conflict(new { error = "Exercise is used in a regimen and cannot be deleted." });
            }

            db.Exercises.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        });
    }

    private static ExerciseDto ToDto(Exercise item) =>
        new(item.Id, item.Name, item.Notes, item.DefaultRestSeconds, item.MuscleGroup, item.CreatedAt, item.UpdatedAt);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
