using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;

namespace MinMax.Service;

public static class ProgressEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/progress", async (
            HttpContext http,
            WorkoutDbContext db,
            Guid? exerciseId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var fromUtc = from?.ToUniversalTime();
            var toUtc = to?.ToUniversalTime();

            var sessionsQuery = Scope(db.Sessions.AsNoTracking(), principal)
                .Include(item => item.RegimenDay)
                .Include(item => item.Sets)
                    .ThenInclude(set => set.Exercise)
                .Where(item => item.Status == SessionStatus.Completed || item.Status == SessionStatus.Abandoned);

            if (fromUtc is not null)
            {
                sessionsQuery = sessionsQuery.Where(item => item.StartedAt >= fromUtc);
            }

            if (toUtc is not null)
            {
                sessionsQuery = sessionsQuery.Where(item => item.StartedAt <= toUtc);
            }

            var sessions = await sessionsQuery
                .OrderBy(item => item.StartedAt)
                .ToListAsync(cancellationToken);

            var sessionVolume = sessions
                .Select(session =>
                {
                    var completed = session.Sets.Where(set => set.Completed && !set.Skipped).ToList();
                    var volume = completed.Sum(set => ProgressAnalytics.SetVolume(set.Reps, set.Weight));
                    var label = session.RegimenDay?.Name
                        ?? session.StartedAt.ToLocalTime().ToString("MMM d");
                    return new SessionVolumePointDto(
                        session.Id,
                        session.StartedAt,
                        label,
                        decimal.Round(volume, 2),
                        completed.Count);
                })
                .Where(point => point.CompletedSets > 0 || point.Volume > 0)
                .ToList();

            var exerciseOptions = sessions
                .SelectMany(session => session.Sets)
                .Where(set => set.Completed && !set.Skipped)
                .GroupBy(set => set.ExerciseId)
                .Select(group =>
                {
                    var exercise = group.First().Exercise;
                    return new ProgressExerciseOptionDto(exercise.Id, exercise.Name, exercise.MuscleGroup);
                })
                .OrderBy(item => item.Name)
                .ToList();

            Guid? selectedExerciseId = exerciseId;
            if (selectedExerciseId is null && exerciseOptions.Count > 0)
            {
                selectedExerciseId = exerciseOptions[0].Id;
            }

            IReadOnlyList<ExerciseTrendPointDto> trend = [];
            if (selectedExerciseId is Guid selected)
            {
                trend = sessions
                    .Select(session =>
                    {
                        var sets = session.Sets
                            .Where(set => set.ExerciseId == selected && set.Completed && !set.Skipped)
                            .Select(set => (set.Reps, set.Weight))
                            .ToList();
                        if (sets.Count == 0)
                        {
                            return null;
                        }

                        var agg = ProgressAnalytics.AggregateExerciseSession(sets);
                        return new ExerciseTrendPointDto(
                            session.Id,
                            session.StartedAt,
                            agg.MaxWeight,
                            agg.AvgWeight,
                            agg.TotalReps,
                            agg.CompletedSets,
                            agg.Volume);
                    })
                    .Where(point => point is not null)
                    .Cast<ExerciseTrendPointDto>()
                    .ToList();
            }

            return Results.Ok(new ProgressDto(
                sessionVolume,
                trend,
                exerciseOptions,
                selectedExerciseId,
                fromUtc,
                toUtc));
        });
    }

    private static AuthPrincipal? GetPrincipal(HttpContext http) =>
        http.Items[AuthPrincipal.HttpContextItemKey] as AuthPrincipal;

    private static IQueryable<Session> Scope(IQueryable<Session> query, AuthPrincipal? principal)
    {
        if (principal?.IsUser == true && principal.UserId is Guid userId)
        {
            return query.Where(item => item.CreatedByUserId == userId);
        }

        return query;
    }
}
