namespace MinMax.Application.Contracts;

public sealed record ExerciseMuscleDto(
    Guid MuscleGroupId,
    string Slug,
    string Name,
    string Role,
    decimal Activation,
    string? BodyView,
    string? CoarseBucket);

public sealed record ExerciseMuscleInput(
    Guid MuscleGroupId,
    string Role,
    decimal? Activation);

public sealed record ReplaceExerciseMusclesRequest(
    IReadOnlyList<ExerciseMuscleInput> Muscles);
