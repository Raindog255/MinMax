using MinMax.Application.Contracts;

namespace MinMax.Application;

public static class TrainingPlan
{
    /// <summary>The day after the last one completed, wrapping around; else the first day that has exercises.</summary>
    public static RegimenDayDto? NextDay(
        IReadOnlyList<RegimenDetailDto> activeRegimens,
        IEnumerable<SessionSummaryDto> sessions)
    {
        foreach (var session in sessions
            .Where(item => item.Status == "completed" && item.RegimenDayId is not null)
            .OrderByDescending(item => item.StartedAt))
        {
            var regimen = activeRegimens.FirstOrDefault(item => item.Days.Any(day => day.Id == session.RegimenDayId));
            if (regimen is null)
            {
                continue;
            }

            var days = regimen.Days.OrderBy(day => day.SortOrder).ToList();
            var last = days.FindIndex(day => day.Id == session.RegimenDayId);
            return Enumerable.Range(1, days.Count)
                .Select(offset => days[(last + offset) % days.Count])
                .FirstOrDefault(day => day.Exercises.Count > 0);
        }

        return activeRegimens
            .SelectMany(regimen => regimen.Days.OrderBy(day => day.SortOrder))
            .FirstOrDefault(day => day.Exercises.Count > 0);
    }
}

/// <summary>Which set the runner asks for next.</summary>
public static class RunOrder
{
    public static bool IsOpen(SessionSetDto set) => !set.Completed && !set.Skipped;

    /// <summary>Sets of one planned exercise share a key. The same exercise can also be in the warmup, as its own group.</summary>
    public static (bool Warmup, Guid Id) KeyOf(SessionSetDto set) => (set.IsWarmup, set.RegimenExerciseId ?? set.ExerciseId);

    /// <summary>
    /// The chosen exercise until it's done, then the next open one. Once you're past the warmup, what's left of it
    /// waits until the exercises are done, so it never cuts in between them.
    /// </summary>
    public static SessionSetDto? Next(IReadOnlyList<SessionSetDto> sets, (bool Warmup, Guid Id)? chosen)
    {
        var inWarmup = chosen?.Warmup ?? !sets.Any(item => !item.IsWarmup && !IsOpen(item));
        return sets.FirstOrDefault(item => IsOpen(item) && KeyOf(item) == chosen)
            ?? sets.FirstOrDefault(item => IsOpen(item) && item.IsWarmup == inWarmup)
            ?? sets.FirstOrDefault(IsOpen);
    }
}

/// <summary>What the runner fills in before you lift: today's previous set, then the plan, then last time.</summary>
public static class SetPrefill
{
    public static decimal? Weight(
        SessionSetDto set,
        IEnumerable<SessionSetDto> sameExercise,
        IReadOnlyList<SessionSetDto> lastTime)
    {
        var previous = sameExercise.LastOrDefault(item => item.Completed && item.SetIndex < set.SetIndex);
        if (previous is not null)
        {
            return previous.Weight;
        }

        return set.TargetWeight ?? Matching(set, lastTime)?.Weight;
    }

    public static int? Reps(SessionSetDto set, IReadOnlyList<SessionSetDto> lastTime) =>
        set.TargetReps ?? set.TargetRepsMin ?? Matching(set, lastTime)?.Reps ?? set.TargetRepsMax;

    /// <summary>The planned time, like reps. Running the timer replaces it with the real one.</summary>
    public static int? Seconds(SessionSetDto set, IReadOnlyList<SessionSetDto> lastTime) =>
        set.TargetDurationSeconds ?? Matching(set, lastTime)?.DurationSeconds;

    /// <summary>Shown as a hint only: distance is read off a machine or a watch, so a plan's number isn't a fair guess.</summary>
    public static decimal? DistanceHint(SessionSetDto set, IReadOnlyList<SessionSetDto> lastTime) =>
        set.TargetDistanceMeters ?? Matching(set, lastTime)?.DistanceMeters;

    /// <summary>
    /// The planned %1RM, scaled when the weight differs from the plan. A suggestion only: RPE and %1RM are
    /// never filled in, because a target saved untouched looks like something you measured.
    /// </summary>
    public static decimal? PlannedPercent1Rm(SessionSetDto set, decimal? weight) =>
        set.TargetPercent1Rm is decimal percent && set.TargetWeight is > 0 && weight is > 0
            ? decimal.Round(percent * weight.Value / set.TargetWeight.Value, 1)
            : set.TargetPercent1Rm;

    public static decimal WeightStep(string unit, decimal? current) => unit == "kg"
        ? current is null or < 20 ? 1m : 2.5m
        : current is null or < 50 ? 2.5m : 5m;

    private static SessionSetDto? Matching(SessionSetDto set, IReadOnlyList<SessionSetDto> lastTime) =>
        lastTime.FirstOrDefault(item => item.Completed && item.SetIndex == set.SetIndex)
        ?? lastTime.LastOrDefault(item => item.Completed);
}
