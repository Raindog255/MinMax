namespace MinMax.Application.Contracts;

public sealed record ExerciseDto(
    Guid Id,
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ExerciseMuscleDto> Muscles);

public sealed record CreateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    IReadOnlyList<ExerciseMuscleInput>? Muscles = null);

public sealed record UpdateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    IReadOnlyList<ExerciseMuscleInput>? Muscles = null);
