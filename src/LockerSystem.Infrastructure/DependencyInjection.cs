using LockerSystem.Domain.Security;
using LockerSystem.Infrastructure.Persistence;
using LockerSystem.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using LockerSystem.Infrastructure.Persistence.Queries;
using LockerSystem.Application.Abstractions;
using LockerSystem.Infrastructure.Persistence.Repositories;

namespace LockerSystem.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers everything the Infrastructure layer provides.</summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString)
    {
        // Scoped by default: one DbContext per web request.
        services.AddDbContext<LockerSystemDbContext>(options =>
            options.UseNpgsql(connectionString));
        
        // Scoped, because it uses the scoped DbContext (never Singleton: captive dependency!)
        services.AddScoped<LockerWallQueries>();

        // Singleton: no changing state, safe to share.
        services.AddSingleton<IPinHasher, Pbkdf2PinHasher>();
        
        // Repositories and unit of work: scoped, so they share the request's single DbContext.
        services.AddScoped<ILockerRepository, LockerRepository>();
        services.AddScoped<IRentalRepository, RentalRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        return services;
    }
}