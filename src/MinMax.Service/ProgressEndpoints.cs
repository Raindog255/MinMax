using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;
using MinMax.Infrastructure.Entities;
using static MinMax.Service.SessionOwnership;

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

            var sessionsQuery = db.Sessions.AsNoTracking().OwnedBy(principal)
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
                    var completed = session.Sets.Where(set => set.Completed && !set.Skipped && !set.IsWarmup).ToList();
                    var volume = completed.Sum(set => ProgressAnalytics.SetVolume(set.Reps, set.Weight));
                    var label = session.RegimenDay?.Name ?? session.RegimenDayName ?? "Workout";
                    return new SessionVolumePointDto(
                        session.Id,
                        session.StartedAt,
                        label,
                        decimal.Round(volume, 2),
                        completed.Count,
                        completed.Where(set => set.Exercise.Kind == ExerciseKinds.Cardio).Sum(set => set.DurationSeconds ?? 0));
                })
                .Where(point => point.CompletedSets > 0 || point.Volume > 0)
                .ToList();

            var exerciseOptions = sessions
                .SelectMany(session => session.Sets)
                .Where(set => set.Completed && !set.Skipped && !set.IsWarmup)
                .GroupBy(set => set.ExerciseId)
                .Select(group =>
                {
                    var exercise = group.First().Exercise;
                    return new ProgressExerciseOptionDto(exercise.Id, exercise.Name, exercise.MuscleGroup, exercise.Kind);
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
                            .Where(set => set.ExerciseId == selected && set.Completed && !set.Skipped && !set.IsWarmup)
                            .ToList();
                        if (sets.Count == 0)
                        {
                            return null;
                        }

                        var agg = ProgressAnalytics.AggregateExerciseSession(sets.Select(set => (set.Reps, set.Weight)));
                        var timed = ProgressAnalytics.AggregateTimedSession(sets.Select(set => (set.DurationSeconds, set.DistanceMeters, set.HeartRate)));
                        return new ExerciseTrendPointDto(
                            session.Id,
                            session.StartedAt,
                            agg.MaxWeight,
                            agg.AvgWeight,
                            agg.TotalReps,
                            agg.CompletedSets,
                            agg.Volume,
                            timed.LongestSeconds,
                            timed.TotalSeconds,
                            timed.DistanceMeters,
                            timed.SecondsWithDistance,
                            timed.AvgHeartRate);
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

        app.MapGet("/progress/muscle-heat", async (
            HttpContext http,
            WorkoutDbContext db,
            DateTimeOffset? asOf,
            CancellationToken cancellationToken) =>
        {
            var principal = GetPrincipal(http);
            var asOfUtc = (asOf ?? DateTimeOffset.UtcNow).ToUniversalTime();
            var lookbackStart = asOfUtc.AddDays(-MuscleHeatAnalytics.LookbackDays);

            var muscleGroups = await db.MuscleGroups
                .AsNoTracking()
                .OrderBy(item => item.SortOrder)
                .ToListAsync(cancellationToken);

            var mappings = await db.ExerciseMuscles
                .AsNoTracking()
                .Include(item => item.MuscleGroup)
                .Include(item => item.Exercise)
                .ToListAsync(cancellationToken);

            var mappingsByExercise = mappings
                .GroupBy(item => item.ExerciseId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var sets = await db.SessionSets
                .AsNoTracking()
                .OwnedBy(principal)
                .Include(set => set.Session)
                .Include(set => set.Exercise)
                .Where(set => set.Completed && !set.Skipped && !set.IsWarmup)
                .Where(set => set.LoggedAt >= lookbackStart && set.LoggedAt <= asOfUtc)
                .Where(set => set.Session.Status != SessionStatus.Abandoned
                    || (set.Completed && !set.Skipped))
                .ToListAsync(cancellationToken);

            var heatByMuscle = muscleGroups.ToDictionary(item => item.Id, _ => 0d);
            var contributors = muscleGroups.ToDictionary(
                item => item.Id,
                _ => new Dictionary<Guid, (string Name, double Contribution, DateTimeOffset LastLoggedAt)>());

            var loads = new List<(string Muscle, Guid SessionId, decimal Load)>();
            foreach (var set in sets)
            {
                if (!mappingsByExercise.TryGetValue(set.ExerciseId, out var links) || links.Count == 0)
                {
                    continue;
                }

                var stimulus = MuscleHeatAnalytics.SetStimulus(
                    set.Reps, set.Weight, set.Rpe, set.Percent1Rm, set.DurationSeconds, set.Exercise.Kind == ExerciseKinds.Cardio);
                if (stimulus <= 0)
                {
                    continue;
                }

                var ageHours = MuscleHeatAnalytics.AgeHours(set.LoggedAt, asOfUtc);
                foreach (var link in links)
                {
                    var load = stimulus * link.Activation;
                    loads.Add((link.MuscleGroup.Slug, set.SessionId, load));
                    var decayed = MuscleHeatAnalytics.ApplyDecay(load, ageHours);
                    heatByMuscle[link.MuscleGroupId] = heatByMuscle.GetValueOrDefault(link.MuscleGroupId) + decayed;

                    var bag = contributors[link.MuscleGroupId];
                    if (bag.TryGetValue(set.ExerciseId, out var existing))
                    {
                        bag[set.ExerciseId] = (
                            existing.Name,
                            existing.Contribution + decayed,
                            set.LoggedAt > existing.LastLoggedAt ? set.LoggedAt : existing.LastLoggedAt);
                    }
                    else
                    {
                        bag[set.ExerciseId] = (set.Exercise.Name, decayed, set.LoggedAt);
                    }
                }
            }

            var rawBySlug = muscleGroups.ToDictionary(
                item => item.Slug,
                item => heatByMuscle.GetValueOrDefault(item.Id));
            var intensities = MuscleHeatAnalytics.NormalizeIntensities(rawBySlug, MuscleHeatAnalytics.PeakSessionLoad(loads));

            var regions = muscleGroups.Select(group =>
            {
                var heat = heatByMuscle.GetValueOrDefault(group.Id);
                var intensity = intensities.GetValueOrDefault(group.Slug);
                var recent = contributors[group.Id]
                    .OrderByDescending(item => item.Value.Contribution)
                    .Take(5)
                    .Select(item => new MuscleHeatContributorDto(
                        item.Key,
                        item.Value.Name,
                        Math.Round(item.Value.Contribution, 2),
                        item.Value.LastLoggedAt))
                    .ToList();

                return new MuscleHeatRegionDto(
                    group.Id,
                    group.Slug,
                    group.Name,
                    group.BodyView,
                    Math.Round(heat, 4),
                    Math.Round(intensity, 4),
                    recent);
            }).ToList();

            return Results.Ok(new MuscleHeatDto(
                asOfUtc,
                MuscleHeatAnalytics.HalfLifeHours,
                MuscleHeatAnalytics.LookbackDays,
                regions));
        });
    }
}
