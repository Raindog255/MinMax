using Microsoft.EntityFrameworkCore;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class ExerciseEndpoints
{
    public const string RolePrimary = "primary";
    public const string RoleSecondary = "secondary";
    public const decimal DefaultPrimaryActivation = 1.0m;
    public const decimal DefaultSecondaryActivation = 0.35m;
    public const int MaxSecondaryCount = 4;

    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/exercises");

        group.MapGet("/", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Exercises
                .AsNoTracking()
                .Include(item => item.ExerciseMuscles)
                    .ThenInclude(link => link.MuscleGroup)
                .OrderBy(item => item.Name)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(ToDto).ToList());
        });

        group.MapGet("/{id:guid}", async (Guid id, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.Exercises
                .AsNoTracking()
                .Include(x => x.ExerciseMuscles)
                    .ThenInclude(link => link.MuscleGroup)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            return item is null ? Results.NotFound() : Results.Ok(ToDto(item));
        });

        group.MapPost("/", async (CreateExerciseRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            if (request.Kind is not null && !ExerciseKinds.All.Contains(request.Kind))
            {
                return Results.BadRequest(new { error = "Kind must be strength, timed or cardio." });
            }

            var muscleError = await ValidateMuscleInputsAsync(db, request.Muscles, cancellationToken);
            if (muscleError is not null)
            {
                return Results.BadRequest(new { error = muscleError });
            }

            var now = DateTimeOffset.UtcNow;
            var entity = new Exercise
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Kind = request.Kind ?? ExerciseKinds.Strength,
                Notes = TrimOrNull(request.Notes),
                DefaultRestSeconds = request.DefaultRestSeconds,
                MuscleGroup = TrimOrNull(request.MuscleGroup),
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Exercises.Add(entity);
            if (request.Muscles is { Count: > 0 })
            {
                await ReplaceMusclesAsync(db, entity, request.Muscles, syncLegacyGroup: entity.MuscleGroup is null, cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);

            await db.Entry(entity).Collection(item => item.ExerciseMuscles).Query()
                .Include(link => link.MuscleGroup)
                .LoadAsync(cancellationToken);

            return Results.Created($"/exercises/{entity.Id}", ToDto(entity));
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateExerciseRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            if (request.Kind is not null && !ExerciseKinds.All.Contains(request.Kind))
            {
                return Results.BadRequest(new { error = "Kind must be strength, timed or cardio." });
            }

            var entity = await db.Exercises
                .Include(item => item.ExerciseMuscles)
                    .ThenInclude(link => link.MuscleGroup)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            if (request.Muscles is not null)
            {
                var muscleError = await ValidateMuscleInputsAsync(db, request.Muscles, cancellationToken);
                if (muscleError is not null)
                {
                    return Results.BadRequest(new { error = muscleError });
                }
            }

            entity.Name = request.Name.Trim();
            entity.Kind = request.Kind ?? entity.Kind;
            entity.Notes = TrimOrNull(request.Notes);
            entity.DefaultRestSeconds = request.DefaultRestSeconds;
            entity.MuscleGroup = TrimOrNull(request.MuscleGroup);
            entity.UpdatedAt = DateTimeOffset.UtcNow;

            if (request.Muscles is not null)
            {
                await ReplaceMusclesAsync(db, entity, request.Muscles, syncLegacyGroup: entity.MuscleGroup is null, cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToDto(entity));
        });

        group.MapPut("/{id:guid}/muscles", async (
            Guid id,
            ReplaceExerciseMusclesRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var entity = await db.Exercises
                .Include(item => item.ExerciseMuscles)
                    .ThenInclude(link => link.MuscleGroup)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            var muscleError = await ValidateMuscleInputsAsync(db, request.Muscles, cancellationToken);
            if (muscleError is not null)
            {
                return Results.BadRequest(new { error = muscleError });
            }

            await ReplaceMusclesAsync(db, entity, request.Muscles, syncLegacyGroup: true, cancellationToken);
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

            var hasHistory = await db.SessionSets.AnyAsync(x => x.ExerciseId == id, cancellationToken);
            if (hasHistory)
            {
                return Results.Conflict(new { error = "Exercise has logged sets in your history and cannot be deleted." });
            }

            db.Exercises.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        });
    }

    internal static async Task<string?> ValidateMuscleInputsAsync(
        WorkoutDbContext db,
        IReadOnlyList<ExerciseMuscleInput>? muscles,
        CancellationToken cancellationToken)
    {
        if (muscles is null || muscles.Count == 0)
        {
            return null;
        }

        if (muscles.Select(item => item.MuscleGroupId).Distinct().Count() != muscles.Count)
        {
            return "Duplicate muscle groups are not allowed.";
        }

        var primaries = muscles.Where(item => NormalizeRole(item.Role) == RolePrimary).ToList();
        if (primaries.Count == 0)
        {
            return "At least one primary muscle is required when mappings are provided.";
        }

        if (primaries.Count > 1)
        {
            return "Only one primary muscle is allowed.";
        }

        var secondaries = muscles.Count - primaries.Count;
        if (secondaries > MaxSecondaryCount)
        {
            return $"At most {MaxSecondaryCount} secondary muscles are allowed.";
        }

        foreach (var input in muscles)
        {
            var role = NormalizeRole(input.Role);
            if (role is not (RolePrimary or RoleSecondary))
            {
                return "Role must be primary or secondary.";
            }

            var activation = ResolveActivation(role, input.Activation);
            if (activation < 0m || activation > 1m)
            {
                return "Activation must be between 0 and 1.";
            }
        }

        var ids = muscles.Select(item => item.MuscleGroupId).ToList();
        var found = await db.MuscleGroups.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        if (found.Count != ids.Count)
        {
            return "One or more muscle groups were not found.";
        }

        return null;
    }

    internal static async Task ReplaceMusclesAsync(
        WorkoutDbContext db,
        Exercise entity,
        IReadOnlyList<ExerciseMuscleInput> muscles,
        bool syncLegacyGroup,
        CancellationToken cancellationToken)
    {
        if (entity.ExerciseMuscles.Count > 0)
        {
            db.ExerciseMuscles.RemoveRange(entity.ExerciseMuscles);
            entity.ExerciseMuscles.Clear();
        }

        if (muscles.Count == 0)
        {
            return;
        }

        var groupIds = muscles.Select(item => item.MuscleGroupId).ToList();
        var groups = await db.MuscleGroups
            .Where(item => groupIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        foreach (var input in muscles)
        {
            var role = NormalizeRole(input.Role);
            var link = new ExerciseMuscle
            {
                Id = Guid.NewGuid(),
                ExerciseId = entity.Id,
                MuscleGroupId = input.MuscleGroupId,
                MuscleGroup = groups[input.MuscleGroupId],
                Role = role,
                Activation = ResolveActivation(role, input.Activation)
            };
            entity.ExerciseMuscles.Add(link);
            db.ExerciseMuscles.Add(link);
        }

        if (syncLegacyGroup)
        {
            var primary = entity.ExerciseMuscles.FirstOrDefault(item => item.Role == RolePrimary);
            if (primary?.MuscleGroup?.CoarseBucket is string bucket)
            {
                entity.MuscleGroup = bucket;
            }
        }
    }

    internal static string NormalizeRole(string? role) =>
        string.IsNullOrWhiteSpace(role) ? RolePrimary : role.Trim().ToLowerInvariant();

    internal static decimal ResolveActivation(string role, decimal? activation)
    {
        if (activation is not null)
        {
            return decimal.Round(activation.Value, 3);
        }

        return role == RoleSecondary ? DefaultSecondaryActivation : DefaultPrimaryActivation;
    }

    private static ExerciseDto ToDto(Exercise item) =>
        new(
            item.Id,
            item.Name,
            item.Notes,
            item.DefaultRestSeconds,
            item.MuscleGroup,
            item.CreatedAt,
            item.UpdatedAt,
            item.ExerciseMuscles
                .OrderBy(link => link.Role == RolePrimary ? 0 : 1)
                .ThenBy(link => link.MuscleGroup?.SortOrder ?? 0)
                .Select(link => new ExerciseMuscleDto(
                    link.MuscleGroupId,
                    link.MuscleGroup?.Slug ?? string.Empty,
                    link.MuscleGroup?.Name ?? string.Empty,
                    link.Role,
                    link.Activation,
                    link.MuscleGroup?.BodyView,
                    link.MuscleGroup?.CoarseBucket))
                .ToList(),
            item.Kind);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
