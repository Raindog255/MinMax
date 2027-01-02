namespace MinMax.Infrastructure.Entities;

public sealed class RegimenExercise
{
    public Guid Id { get; set; }

    public Guid RegimenDayId { get; set; }

    public RegimenDay RegimenDay { get; set; } = null!;

    public Guid ExerciseId { get; set; }

    public Exercise Exercise { get; set; } = null!;

    public int SortOrder { get; set; }

    /// <summary>In the day's warmup, which comes before the exercises and has no load or rest.</summary>
    public bool IsWarmup { get; set; }

    public int TargetSets { get; set; }

    public int? TargetReps { get; set; }

    public int? TargetRepsMin { get; set; }

    public int? TargetRepsMax { get; set; }

    public decimal? TargetWeight { get; set; }

    public decimal? TargetRpe { get; set; }

    public decimal? TargetPercent1Rm { get; set; }

    public int? TargetDurationSeconds { get; set; }

    public decimal? TargetDistanceMeters { get; set; }

    public int? RestSeconds { get; set; }

    public string? Notes { get; set; }

    public ICollection<SessionSet> SessionSets { get; set; } = new List<SessionSet>();
}
