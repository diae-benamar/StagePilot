using Microsoft.Extensions.DependencyInjection;
using StagePilot.Core.Accounts;
using StagePilot.Core.Applications;

namespace StagePilot.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>Enregistre le stockage JSON et le hachage des mots de passe.</summary>
    public static IServiceCollection AddStagePilotInfrastructure(this IServiceCollection services, string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);

        services.AddSingleton<IApplicationRepository>(new JsonApplicationRepository(dataDirectory));
        services.AddSingleton<IUserRepository>(new JsonUserRepository(dataDirectory));
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        return services;
    }
}
