namespace MinMax.Application.Contracts;

public sealed record ExerciseDto(
    Guid Id,
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup);

public sealed record UpdateExerciseRequest(
    string Name,
    string? Notes,
    int? DefaultRestSeconds,
    string? MuscleGroup);
