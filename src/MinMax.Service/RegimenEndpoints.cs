using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class RegimenEndpoints
{
    public static void Map(WebApplication app)
    {
        var regimens = app.MapGroup("/regimens");

        regimens.MapGet("/", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Regimens
                .AsNoTracking()
                .OrderByDescending(item => item.IsActive)
                .ThenBy(item => item.Name)
                .Select(item => new RegimenSummaryDto(
                    item.Id,
                    item.Name,
                    item.Description,
                    item.IsActive,
                    item.Days.Count,
                    item.CreatedAt,
                    item.UpdatedAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(items);
        });

        regimens.MapGet("/{id:guid}", async (Guid id, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var detail = await LoadDetailAsync(db, id, cancellationToken);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });

        regimens.MapPost("/", async (CreateRegimenRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var now = DateTimeOffset.UtcNow;
            var entity = new Regimen
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Description = TrimOrNull(request.Description),
                IsActive = request.IsActive,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Regimens.Add(entity);
            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadDetailAsync(db, entity.Id, cancellationToken);
            return Results.Created($"/regimens/{entity.Id}", detail);
        });

        regimens.MapPut("/{id:guid}", async (Guid id, UpdateRegimenRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var entity = await db.Regimens.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            entity.Name = request.Name.Trim();
            entity.Description = TrimOrNull(request.Description);
            entity.IsActive = request.IsActive;
            entity.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(await LoadDetailAsync(db, id, cancellationToken));
        });

        regimens.MapDelete("/{id:guid}", async (Guid id, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Regimens.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            db.Regimens.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        });

        regimens.MapPost("/{id:guid}/days", async (Guid id, CreateRegimenDayRequest request, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var regimen = await db.Regimens.Include(x => x.Days).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (regimen is null)
            {
                return Results.NotFound();
            }

            var day = new RegimenDay
            {
                Id = Guid.NewGuid(),
                RegimenId = id,
                Name = request.Name.Trim(),
                Notes = TrimOrNull(request.Notes),
                SortOrder = regimen.Days.Count == 0 ? 0 : regimen.Days.Max(x => x.SortOrder) + 1
            };

            db.RegimenDays.Add(day);
            regimen.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/regimens/{id}", await LoadDetailAsync(db, id, cancellationToken));
        });

        regimens.MapPut("/{regimenId:guid}/days/{dayId:guid}", async (
            Guid regimenId,
            Guid dayId,
            UpdateRegimenDayRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "Name is required." });
            }

            var day = await db.RegimenDays.FirstOrDefaultAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (day is null)
            {
                return Results.NotFound();
            }

            day.Name = request.Name.Trim();
            day.Notes = TrimOrNull(request.Notes);
            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapDelete("/{regimenId:guid}/days/{dayId:guid}", async (
            Guid regimenId,
            Guid dayId,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var day = await db.RegimenDays.FirstOrDefaultAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (day is null)
            {
                return Results.NotFound();
            }

            db.RegimenDays.Remove(day);
            await CompactDayOrderAsync(db, regimenId, dayId, cancellationToken);
            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapPost("/{regimenId:guid}/days/{dayId:guid}/duplicate", async (
            Guid regimenId,
            Guid dayId,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var days = await db.RegimenDays
                .Include(x => x.Exercises)
                .Where(x => x.RegimenId == regimenId)
                .OrderBy(x => x.SortOrder)
                .ToListAsync(cancellationToken);
            var source = days.FirstOrDefault(x => x.Id == dayId);
            if (source is null)
            {
                return Results.NotFound();
            }

            var copy = new RegimenDay
            {
                Id = Guid.NewGuid(),
                RegimenId = regimenId,
                Name = RegimenNaming.CopyName(source.Name, days.Select(x => x.Name)),
                Notes = source.Notes
            };
            foreach (var item in source.Exercises.OrderBy(x => x.SortOrder))
            {
                copy.Exercises.Add(new RegimenExercise
                {
                    Id = Guid.NewGuid(),
                    RegimenDayId = copy.Id,
                    ExerciseId = item.ExerciseId,
                    SortOrder = copy.Exercises.Count,
                    IsWarmup = item.IsWarmup,
                    TargetSets = item.TargetSets,
                    TargetReps = item.TargetReps,
                    TargetRepsMin = item.TargetRepsMin,
                    TargetRepsMax = item.TargetRepsMax,
                    TargetWeight = item.TargetWeight,
                    TargetRpe = item.TargetRpe,
                    TargetPercent1Rm = item.TargetPercent1Rm,
                    TargetDurationSeconds = item.TargetDurationSeconds,
                    TargetDistanceMeters = item.TargetDistanceMeters,
                    RestSeconds = item.RestSeconds,
                    Notes = item.Notes
                });
            }

            days.Insert(days.IndexOf(source) + 1, copy);
            for (var i = 0; i < days.Count; i++)
            {
                days[i].SortOrder = i;
            }

            db.RegimenDays.Add(copy);
            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/regimens/{regimenId}", await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapPut("/{regimenId:guid}/days/reorder", async (
            Guid regimenId,
            ReorderDaysRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var days = await db.RegimenDays.Where(x => x.RegimenId == regimenId).ToListAsync(cancellationToken);
            if (days.Count == 0)
            {
                return Results.NotFound();
            }

            if (request.DayIds.Count != days.Count || request.DayIds.Distinct().Count() != days.Count
                || request.DayIds.Any(id => days.All(day => day.Id != id)))
            {
                return Results.BadRequest(new { error = "DayIds must list every day in the regimen exactly once." });
            }

            for (var i = 0; i < request.DayIds.Count; i++)
            {
                days.First(day => day.Id == request.DayIds[i]).SortOrder = i;
            }

            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapPost("/{regimenId:guid}/days/{dayId:guid}/exercises", async (
            Guid regimenId,
            Guid dayId,
            CreateRegimenExerciseRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var day = await db.RegimenDays
                .Include(x => x.Exercises)
                .FirstOrDefaultAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (day is null)
            {
                return Results.NotFound();
            }

            var exerciseExists = await db.Exercises.AnyAsync(x => x.Id == request.ExerciseId, cancellationToken);
            if (!exerciseExists)
            {
                return Results.BadRequest(new { error = "Exercise not found." });
            }

            if (request.TargetSets < 1)
            {
                return Results.BadRequest(new { error = "TargetSets must be at least 1." });
            }

            if (WorkLimits.Problem(request.TargetDurationSeconds, request.TargetDistanceMeters) is { } problem)
            {
                return Results.BadRequest(new { error = problem });
            }

            var entity = new RegimenExercise
            {
                Id = Guid.NewGuid(),
                RegimenDayId = dayId,
                ExerciseId = request.ExerciseId,
                SortOrder = day.Exercises.Count == 0 ? 0 : day.Exercises.Max(x => x.SortOrder) + 1,
                IsWarmup = request.IsWarmup,
                TargetSets = request.TargetSets,
                TargetReps = request.TargetReps,
                TargetRepsMin = request.TargetRepsMin,
                TargetRepsMax = request.TargetRepsMax,
                TargetWeight = request.TargetWeight,
                TargetRpe = request.TargetRpe,
                TargetPercent1Rm = request.TargetPercent1Rm,
                TargetDurationSeconds = request.TargetDurationSeconds,
                TargetDistanceMeters = request.TargetDistanceMeters,
                RestSeconds = request.RestSeconds,
                Notes = TrimOrNull(request.Notes)
            };

            KeepWarmupLight(entity);
            db.RegimenExercises.Add(entity);
            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/regimens/{regimenId}", await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapPut("/{regimenId:guid}/days/{dayId:guid}/exercises/{exerciseId:guid}", async (
            Guid regimenId,
            Guid dayId,
            Guid exerciseId,
            UpdateRegimenExerciseRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var entity = await db.RegimenExercises
                .FirstOrDefaultAsync(x => x.Id == exerciseId && x.RegimenDayId == dayId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            var dayBelongs = await db.RegimenDays.AnyAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (!dayBelongs)
            {
                return Results.NotFound();
            }

            var exerciseExists = await db.Exercises.AnyAsync(x => x.Id == request.ExerciseId, cancellationToken);
            if (!exerciseExists)
            {
                return Results.BadRequest(new { error = "Exercise not found." });
            }

            if (request.TargetSets < 1)
            {
                return Results.BadRequest(new { error = "TargetSets must be at least 1." });
            }

            if (WorkLimits.Problem(request.TargetDurationSeconds, request.TargetDistanceMeters) is { } problem)
            {
                return Results.BadRequest(new { error = problem });
            }

            entity.ExerciseId = request.ExerciseId;
            entity.TargetSets = request.TargetSets;
            entity.TargetReps = request.TargetReps;
            entity.TargetRepsMin = request.TargetRepsMin;
            entity.TargetRepsMax = request.TargetRepsMax;
            entity.TargetWeight = request.TargetWeight;
            entity.TargetRpe = request.TargetRpe;
            entity.TargetPercent1Rm = request.TargetPercent1Rm;
            entity.TargetDurationSeconds = request.TargetDurationSeconds;
            entity.TargetDistanceMeters = request.TargetDistanceMeters;
            entity.RestSeconds = request.RestSeconds;
            entity.Notes = TrimOrNull(request.Notes);
            KeepWarmupLight(entity);

            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapDelete("/{regimenId:guid}/days/{dayId:guid}/exercises/{exerciseId:guid}", async (
            Guid regimenId,
            Guid dayId,
            Guid exerciseId,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var entity = await db.RegimenExercises
                .FirstOrDefaultAsync(x => x.Id == exerciseId && x.RegimenDayId == dayId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            var dayBelongs = await db.RegimenDays.AnyAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (!dayBelongs)
            {
                return Results.NotFound();
            }

            db.RegimenExercises.Remove(entity);
            await CompactExerciseOrderAsync(db, dayId, exerciseId, cancellationToken);
            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });

        regimens.MapPut("/{regimenId:guid}/days/{dayId:guid}/exercises/reorder", async (
            Guid regimenId,
            Guid dayId,
            ReorderExercisesRequest request,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var dayBelongs = await db.RegimenDays.AnyAsync(x => x.Id == dayId && x.RegimenId == regimenId, cancellationToken);
            if (!dayBelongs)
            {
                return Results.NotFound();
            }

            var exercises = await db.RegimenExercises.Where(x => x.RegimenDayId == dayId).ToListAsync(cancellationToken);
            if (exercises.Count == 0)
            {
                return Results.NotFound();
            }

            if (request.ExerciseIds.Count != exercises.Count || request.ExerciseIds.Distinct().Count() != exercises.Count
                || request.ExerciseIds.Any(id => exercises.All(item => item.Id != id)))
            {
                return Results.BadRequest(new { error = "ExerciseIds must list every prescription on the day exactly once." });
            }

            for (var i = 0; i < request.ExerciseIds.Count; i++)
            {
                exercises.First(item => item.Id == request.ExerciseIds[i]).SortOrder = i;
            }

            await TouchRegimenAsync(db, regimenId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(await LoadDetailAsync(db, regimenId, cancellationToken));
        });
    }

    private static async Task<RegimenDetailDto?> LoadDetailAsync(WorkoutDbContext db, Guid id, CancellationToken cancellationToken)
    {
        var regimen = await db.Regimens
            .AsNoTracking()
            .Include(item => item.Days)
                .ThenInclude(day => day.Exercises)
                    .ThenInclude(exercise => exercise.Exercise)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (regimen is null)
        {
            return null;
        }

        var days = regimen.Days
            .OrderBy(day => day.SortOrder)
            .Select(day => new RegimenDayDto(
                day.Id,
                day.RegimenId,
                day.SortOrder,
                day.Name,
                day.Notes,
                day.Exercises
                    .OrderByDescending(exercise => exercise.IsWarmup)
                    .ThenBy(exercise => exercise.SortOrder)
                    .Select(exercise => new RegimenExerciseDto(
                        exercise.Id,
                        exercise.RegimenDayId,
                        exercise.ExerciseId,
                        exercise.Exercise.Name,
                        exercise.SortOrder,
                        exercise.TargetSets,
                        exercise.TargetReps,
                        exercise.TargetRepsMin,
                        exercise.TargetRepsMax,
                        exercise.TargetWeight,
                        exercise.TargetRpe,
                        exercise.TargetPercent1Rm,
                        exercise.RestSeconds,
                        exercise.Notes,
                        exercise.Exercise.Kind,
                        exercise.TargetDurationSeconds,
                        exercise.TargetDistanceMeters,
                        exercise.IsWarmup))
                    .ToList()))
            .ToList();

        return new RegimenDetailDto(
            regimen.Id,
            regimen.Name,
            regimen.Description,
            regimen.IsActive,
            regimen.CreatedAt,
            regimen.UpdatedAt,
            days);
    }

    /// <summary>A warmup is checked off, so it only keeps targets you can follow along with.</summary>
    private static void KeepWarmupLight(RegimenExercise item)
    {
        if (item.IsWarmup)
        {
            (item.TargetWeight, item.TargetRpe, item.TargetPercent1Rm) = (null, null, null);
            (item.TargetDistanceMeters, item.RestSeconds) = (null, null);
        }
    }

    private static async Task TouchRegimenAsync(WorkoutDbContext db, Guid regimenId, CancellationToken cancellationToken)
    {
        var regimen = await db.Regimens.FirstOrDefaultAsync(x => x.Id == regimenId, cancellationToken);
        if (regimen is not null)
        {
            regimen.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private static async Task CompactDayOrderAsync(WorkoutDbContext db, Guid regimenId, Guid removedDayId, CancellationToken cancellationToken)
    {
        var days = await db.RegimenDays
            .Where(x => x.RegimenId == regimenId && x.Id != removedDayId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(cancellationToken);

        for (var i = 0; i < days.Count; i++)
        {
            days[i].SortOrder = i;
        }
    }

    private static async Task CompactExerciseOrderAsync(WorkoutDbContext db, Guid dayId, Guid removedId, CancellationToken cancellationToken)
    {
        var exercises = await db.RegimenExercises
            .Where(x => x.RegimenDayId == dayId && x.Id != removedId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(cancellationToken);

        for (var i = 0; i < exercises.Count; i++)
        {
            exercises[i].SortOrder = i;
        }
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
