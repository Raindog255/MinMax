namespace MinMax.Infrastructure.Entities;

public sealed class ExerciseMuscle
{
    public Guid Id { get; set; }

    public Guid ExerciseId { get; set; }

    public Exercise Exercise { get; set; } = null!;

    public Guid MuscleGroupId { get; set; }

    public MuscleGroup MuscleGroup { get; set; } = null!;

    /// <summary>primary | secondary</summary>
    public string Role { get; set; } = "primary";

    /// <summary>0–1 contribution when the exercise is performed.</summary>
    public decimal Activation { get; set; } = 1.0m;
}
