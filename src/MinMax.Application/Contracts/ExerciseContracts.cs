namespace MinMax.Application.Contracts;

/// <summary>What a set of an exercise is measured in.</summary>
public static class ExerciseKinds
{
    /// <summary>Weight and reps.</summary>
    public const string Strength = "strength";

    /// <summary>Time, with optional weight: planks, hangs, carries.</summary>
    public const string Timed = "timed";

    /// <summary>Time, with optional distance and heart rate.</summary>
    public const string Cardio = "cardio";

    public static readonly IReadOnlyList<string> All = [Strength, Timed, Cardio];
}

public sealed record ExerciseDto(
    Guid Id,
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ExerciseMuscleDto> Muscles,
    string Kind = ExerciseKinds.Strength);

public sealed record CreateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    IReadOnlyList<ExerciseMuscleInput>? Muscles = null,
    string? Kind = null);

public sealed record UpdateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    IReadOnlyList<ExerciseMuscleInput>? Muscles = null,
    string? Kind = null);
