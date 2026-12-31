using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class SessionEndpoints
{
    public static void Map(WebApplication app)
    {
        var sessions = app.MapGroup("/sessions");

        sessions.MapGet("/", async (HttpContext http, WorkoutDbContext db, int? limit, DateTimeOffset? before, CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var take = Math.Clamp(limit ?? 20, 1, 100);
            var query = Scope(db.Sessions.AsNoTracking(), principal);
            if (before is DateTimeOffset cursor)
            {
                var beforeUtc = cursor.ToUniversalTime();
                query = query.Where(item => item.StartedAt < beforeUtc);
            }

            var items = await query
                .Include(item => item.RegimenDay)!.ThenInclude(day => day!.Regimen)
                .Include(item => item.Sets)
                .OrderByDescending(item => item.StartedAt)
                .Take(take)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(ToSummary).ToList());
        });

        sessions.MapGet("/in-progress", async (HttpContext http, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var session = await Own(db.Sessions.AsNoTracking(), principal)
                .Include(item => item.RegimenDay)!.ThenInclude(day => day!.Regimen)
                .Include(item => item.Sets)
                    .ThenInclude(set => set.Exercise)
                .Include(item => item.Sets)
                    .ThenInclude(set => set.RegimenExercise)
                .Where(item => item.Status == SessionStatus.InProgress)
                .OrderByDescending(item => item.StartedAt)
                .FirstOrDefaultAsync(cancellationToken);

            return session is null ? Results.NoContent() : Results.Ok(ToDetail(session));
        });

        sessions.MapGet("/{id:guid}", async (Guid id, HttpContext http, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var session = await LoadSessionAsync(db, id, cancellationToken);
            if (session is null || !CanAccess(session, principal))
            {
                return Results.NotFound();
            }

            return Results.Ok(ToDetail(session));
        });

        sessions.MapPost("/", async (StartSessionRequest request, HttpContext http, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var day = await db.RegimenDays
                .Include(item => item.Regimen)
                .Include(item => item.Exercises)
                    .ThenInclude(item => item.Exercise)
                .FirstOrDefaultAsync(item => item.Id == request.RegimenDayId, cancellationToken);

            if (day is null)
            {
                return Results.NotFound(new { error = "Regimen day not found." });
            }

            if (day.Exercises.Count == 0)
            {
                return Results.BadRequest(new { error = "Day has no prescriptions to run." });
            }

            var existing = await Own(db.Sessions, principal)
                .Include(item => item.RegimenDay)!.ThenInclude(d => d!.Regimen)
                .Include(item => item.Sets)
                    .ThenInclude(set => set.Exercise)
                .Include(item => item.Sets)
                    .ThenInclude(set => set.RegimenExercise)
                .Where(item => item.Status == SessionStatus.InProgress)
                .OrderByDescending(item => item.StartedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (existing is not null)
            {
                if (existing.RegimenDayId == request.RegimenDayId)
                {
                    return Results.Ok(ToDetail(existing));
                }

                return Results.Conflict(new
                {
                    error = "Another session is already in progress.",
                    sessionId = existing.Id
                });
            }

            var now = DateTimeOffset.UtcNow;
            var session = new Session
            {
                Id = Guid.NewGuid(),
                RegimenDayId = day.Id,
                RegimenDayName = day.Name,
                RegimenName = day.Regimen.Name,
                CreatedByUserId = principal?.IsUser == true ? principal.UserId : null,
                StartedAt = now,
                Status = SessionStatus.InProgress,
                Notes = TrimOrNull(request.Notes)
            };

            foreach (var prescription in day.Exercises.OrderBy(item => item.SortOrder))
            {
                for (var setIndex = 1; setIndex <= prescription.TargetSets; setIndex++)
                {
                    session.Sets.Add(new SessionSet
                    {
                        Id = Guid.NewGuid(),
                        SessionId = session.Id,
                        ExerciseId = prescription.ExerciseId,
                        RegimenExerciseId = prescription.Id,
                        SetIndex = setIndex,
                        Weight = prescription.TargetWeight,
                        Reps = prescription.TargetReps ?? prescription.TargetRepsMin,
                        Rpe = prescription.TargetRpe,
                        Percent1Rm = prescription.TargetPercent1Rm,
                        Completed = false,
                        Skipped = false,
                        LoggedAt = now
                    });
                }
            }

            db.Sessions.Add(session);
            await db.SaveChangesAsync(cancellationToken);

            var created = await LoadSessionAsync(db, session.Id, cancellationToken);
            return Results.Created($"/sessions/{session.Id}", ToDetail(created!));
        });

        sessions.MapPut("/{sessionId:guid}/sets/{setId:guid}", async (
            Guid sessionId,
            Guid setId,
            UpdateSessionSetRequest request,
            HttpContext http,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var session = await db.Sessions
                .Include(item => item.Sets)
                .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

            if (session is null || !CanAccess(session, principal))
            {
                return Results.NotFound();
            }

            if (session.Status != SessionStatus.InProgress)
            {
                return Results.BadRequest(new { error = "Only in-progress sessions can be updated." });
            }

            var set = session.Sets.FirstOrDefault(item => item.Id == setId);
            if (set is null)
            {
                return Results.NotFound();
            }

            if (request.Completed && request.Skipped)
            {
                return Results.BadRequest(new { error = "A set cannot be both completed and skipped." });
            }

            // Correcting a logged set must not move it in time: heat and history depend on when it was done.
            var isCorrection = set.Completed && request.Completed;

            set.Reps = request.Reps;
            set.Weight = request.Weight;
            set.Rpe = request.Rpe;
            set.Percent1Rm = request.Percent1Rm;
            set.Completed = request.Completed;
            set.Skipped = request.Skipped;
            set.RestTakenSeconds = request.RestTakenSeconds;
            if (!isCorrection)
            {
                set.LoggedAt = DateTimeOffset.UtcNow;
            }

            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadSessionAsync(db, sessionId, cancellationToken);
            return Results.Ok(ToDetail(detail!));
        });

        sessions.MapPost("/{id:guid}/complete", async (
            Guid id,
            CompleteSessionRequest? request,
            HttpContext http,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var session = await db.Sessions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (session is null || !CanAccess(session, principal))
            {
                return Results.NotFound();
            }

            if (session.Status != SessionStatus.InProgress)
            {
                return Results.BadRequest(new { error = "Session is not in progress." });
            }

            session.Status = SessionStatus.Completed;
            session.CompletedAt = DateTimeOffset.UtcNow;
            if (request?.Notes is not null)
            {
                session.Notes = TrimOrNull(request.Notes);
            }

            await db.SaveChangesAsync(cancellationToken);
            var detail = await LoadSessionAsync(db, id, cancellationToken);
            return Results.Ok(ToDetail(detail!));
        });

        sessions.MapPost("/{id:guid}/abandon", async (Guid id, HttpContext http, WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var session = await db.Sessions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (session is null || !CanAccess(session, principal))
            {
                return Results.NotFound();
            }

            if (session.Status != SessionStatus.InProgress)
            {
                return Results.BadRequest(new { error = "Session is not in progress." });
            }

            session.Status = SessionStatus.Abandoned;
            session.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadSessionAsync(db, id, cancellationToken);
            return Results.Ok(ToDetail(detail!));
        });

        app.MapGet("/exercises/{id:guid}/last-performance", async (
            Guid id,
            Guid? excludeSessionId,
            HttpContext http,
            WorkoutDbContext db,
            CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var exercise = await db.Exercises.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (exercise is null)
            {
                return Results.NotFound();
            }

            var setsQuery = db.SessionSets
                .AsNoTracking()
                .Where(item => item.ExerciseId == id && item.Completed);

            if (excludeSessionId is Guid excluded)
            {
                setsQuery = setsQuery.Where(item => item.SessionId != excluded);
            }

            var ownerId = OwnerId(principal);
            setsQuery = setsQuery.Where(item => item.Session.CreatedByUserId == ownerId);

            var lastSessionId = await setsQuery
                .OrderByDescending(item => item.LoggedAt)
                .Select(item => (Guid?)item.SessionId)
                .FirstOrDefaultAsync(cancellationToken);

            if (lastSessionId is null)
            {
                return Results.Ok(new ExerciseLastPerformanceDto(exercise.Id, exercise.Name, null, []));
            }

            var sets = await db.SessionSets
                .AsNoTracking()
                .Include(item => item.Exercise)
                .Include(item => item.RegimenExercise)
                .Where(item => item.SessionId == lastSessionId && item.ExerciseId == id)
                .OrderBy(item => item.SetIndex)
                .ToListAsync(cancellationToken);

            var mapped = sets.Select(ToSetDto).ToList();
            return Results.Ok(new ExerciseLastPerformanceDto(
                exercise.Id,
                exercise.Name,
                mapped.Count == 0 ? null : mapped.Max(item => item.LoggedAt),
                mapped));
        });
    }

    private static AuthPrincipal? GetPrincipal(HttpContext http) =>
        http.Items[AuthPrincipal.HttpContextItemKey] as AuthPrincipal;

    private static Guid? OwnerId(AuthPrincipal? principal) =>
        principal?.IsUser == true ? principal.UserId : null;

    /// <summary>
    /// The caller's own workouts. Unlike <see cref="Scope"/>, the shared key only gets the ones started
    /// with it, so another person's open workout never blocks or replaces the household's.
    /// </summary>
    private static IQueryable<Session> Own(IQueryable<Session> query, AuthPrincipal? principal)
    {
        var ownerId = OwnerId(principal);
        return query.Where(item => item.CreatedByUserId == ownerId);
    }

    private static IQueryable<Session> Scope(IQueryable<Session> query, AuthPrincipal? principal)
    {
        if (principal?.IsUser == true && principal.UserId is Guid userId)
        {
            return query.Where(item => item.CreatedByUserId == userId);
        }

        // Shared API key (or missing principal) sees household-wide sessions.
        return query;
    }

    private static bool CanAccess(Session session, AuthPrincipal? principal)
    {
        if (principal?.IsUser != true)
        {
            return true;
        }

        return session.CreatedByUserId == principal.UserId;
    }

    private static async Task<Session?> LoadSessionAsync(WorkoutDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Sessions
            .AsNoTracking()
            .Include(item => item.RegimenDay)!.ThenInclude(day => day!.Regimen)
            .Include(item => item.Sets)
                .ThenInclude(set => set.Exercise)
            .Include(item => item.Sets)
                .ThenInclude(set => set.RegimenExercise)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    private static SessionSummaryDto ToSummary(Session session) =>
        new(
            session.Id,
            session.RegimenDayId,
            session.RegimenDay?.Name ?? session.RegimenDayName,
            session.RegimenDay?.RegimenId,
            session.RegimenDay?.Regimen?.Name ?? session.RegimenName,
            session.CreatedByUserId,
            session.StartedAt,
            session.CompletedAt,
            session.Status,
            session.Sets.Count,
            session.Sets.Count(item => item.Completed || item.Skipped),
            session.Sets.Count(item => item.Skipped),
            session.Sets.Where(item => item.Completed && !item.Skipped)
                .Sum(item => ProgressAnalytics.SetVolume(item.Reps, item.Weight)));

    private static SessionDetailDto ToDetail(Session session)
    {
        // Sets whose prescription was deleted keep their exercises together, in the order they were done.
        var firstLogged = session.Sets
            .GroupBy(item => item.ExerciseId)
            .ToDictionary(group => group.Key, group => group.Min(item => item.LoggedAt));
        var sets = session.Sets
            .OrderBy(item => item.RegimenExercise?.SortOrder ?? int.MaxValue)
            .ThenBy(item => firstLogged[item.ExerciseId])
            .ThenBy(item => item.ExerciseId)
            .ThenBy(item => item.SetIndex)
            .Select(ToSetDto)
            .ToList();

        return new SessionDetailDto(
            session.Id,
            session.RegimenDayId,
            session.RegimenDay?.Name ?? session.RegimenDayName,
            session.RegimenDay?.RegimenId,
            session.RegimenDay?.Regimen?.Name ?? session.RegimenName,
            session.CreatedByUserId,
            session.StartedAt,
            session.CompletedAt,
            session.Status,
            session.Notes,
            sets);
    }

    private static SessionSetDto ToSetDto(SessionSet set)
    {
        var rx = set.RegimenExercise;
        var rest = rx?.RestSeconds ?? set.Exercise.DefaultRestSeconds;
        return new SessionSetDto(
            set.Id,
            set.SessionId,
            set.ExerciseId,
            set.Exercise.Name,
            set.RegimenExerciseId,
            set.SetIndex,
            set.Reps,
            set.Weight,
            set.Rpe,
            set.Percent1Rm,
            set.Completed,
            set.Skipped,
            set.RestTakenSeconds,
            rest,
            rx?.TargetReps,
            rx?.TargetRepsMin,
            rx?.TargetRepsMax,
            rx?.TargetWeight,
            rx?.TargetRpe,
            rx?.TargetPercent1Rm,
            set.LoggedAt,
            rx?.Notes);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
