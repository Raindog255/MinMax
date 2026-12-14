using Microsoft.EntityFrameworkCore;
using MinMax.Application.Contracts;
using MinMax.Infrastructure;

namespace MinMax.Service;

public static class MuscleGroupEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/muscle-groups", async (WorkoutDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.MuscleGroups
                .AsNoTracking()
                .OrderBy(item => item.SortOrder)
                .Select(item => new MuscleGroupDto(
                    item.Id,
                    item.Slug,
                    item.Name,
                    item.BodyView,
                    item.SortOrder,
                    item.CoarseBucket))
                .ToListAsync(cancellationToken);

            return Results.Ok(items);
        });
    }
}
