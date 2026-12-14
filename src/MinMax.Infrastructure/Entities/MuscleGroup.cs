namespace MinMax.Infrastructure.Entities;

public sealed class MuscleGroup
{
    public Guid Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>front | back | both — which silhouette(s) paint this region.</summary>
    public string BodyView { get; set; } = "front";

    public int SortOrder { get; set; }

    /// <summary>Coarse label aligned with legacy exercises.muscle_group seed values.</summary>
    public string? CoarseBucket { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<ExerciseMuscle> ExerciseMuscles { get; set; } = new List<ExerciseMuscle>();
}
