using Advent2026.Solutions;
using AdventBase;
using Microsoft.Extensions.DependencyInjection;

namespace Advent2026;

public static class Advent2026Extension
{
    public static IServiceCollection AddAdvent2026(this IServiceCollection services)
    {
        services.AddSingleton<AdventYear, Advent2026>();
        services.AddTransient<Solution, Solution01>();
        services.AddTransient<Solution, Solution02>();
        services.AddTransient<Solution, Solution03>();
        services.AddTransient<Solution, Solution04>();
        services.AddTransient<Solution, Solution05>();
        services.AddTransient<Solution, Solution06>();
        services.AddTransient<Solution, Solution07>();
        services.AddTransient<Solution, Solution08>();
        services.AddTransient<Solution, Solution09>();
        services.AddTransient<Solution, Solution11>();
        services.AddTransient<Solution, Solution12>();

        services.Add2026Misc();
        return services;
    }

    public static IServiceCollection Add2026Misc(this IServiceCollection services)
    {
        // other services if required
        return services;
    }
}