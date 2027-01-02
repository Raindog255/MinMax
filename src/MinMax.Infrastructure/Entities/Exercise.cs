namespace MinMax.Infrastructure.Entities;

public sealed class Exercise
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>One of <see cref="MinMax.Application.Contracts.ExerciseKinds"/>.</summary>
    public string Kind { get; set; } = Application.Contracts.ExerciseKinds.Strength;

    public string? Notes { get; set; }

    public int? DefaultRestSeconds { get; set; }

    public string? MuscleGroup { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<RegimenExercise> RegimenExercises { get; set; } = new List<RegimenExercise>();

    public ICollection<SessionSet> SessionSets { get; set; } = new List<SessionSet>();

    public ICollection<ExerciseMuscle> ExerciseMuscles { get; set; } = new List<ExerciseMuscle>();
}
