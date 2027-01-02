namespace MinMax.Infrastructure.Entities;

public sealed class SessionSet
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public Session Session { get; set; } = null!;

    public Guid ExerciseId { get; set; }

    public Exercise Exercise { get; set; } = null!;

    public Guid? RegimenExerciseId { get; set; }

    public RegimenExercise? RegimenExercise { get; set; }

    public int SetIndex { get; set; }

    /// <summary>
    /// Part of the warmup when the workout started. Kept here because the plan can change or go away later, and
    /// warmups must stay out of totals, progress and the heatmap.
    /// </summary>
    public bool IsWarmup { get; set; }

    public int? Reps { get; set; }

    public decimal? Weight { get; set; }

    public decimal? Rpe { get; set; }

    public decimal? Percent1Rm { get; set; }

    public int? DurationSeconds { get; set; }

    public decimal? DistanceMeters { get; set; }

    /// <summary>Average over the set, in beats per minute.</summary>
    public int? HeartRate { get; set; }

    public bool Completed { get; set; }

    public bool Skipped { get; set; }

    public int? RestTakenSeconds { get; set; }

    public DateTimeOffset LoggedAt { get; set; }
}
