using LockerSystem.Domain.Security;
using LockerSystem.Infrastructure.Persistence;
using LockerSystem.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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

        // Singleton: no changing state, safe to share.
        services.AddSingleton<IPinHasher, Pbkdf2PinHasher>();

        return services;
    }
}