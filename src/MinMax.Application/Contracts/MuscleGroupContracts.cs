namespace MinMax.Application.Contracts;

public sealed record MuscleGroupDto(
    Guid Id,
    string Slug,
    string Name,
    string BodyView,
    int SortOrder,
    string? CoarseBucket);
