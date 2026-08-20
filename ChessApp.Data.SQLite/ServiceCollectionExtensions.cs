using ChessApp.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChessApp.Data.SQLite;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSQLiteDataAccess(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ChessDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IGameRepository, GameRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
