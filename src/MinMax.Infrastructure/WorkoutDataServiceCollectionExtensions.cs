using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MinMax.Infrastructure;

public static class WorkoutDataServiceCollectionExtensions
{
    public static IServiceCollection AddWorkoutData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<WorkoutDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
