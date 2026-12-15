using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Logic.Context.Master;
using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Models.Context;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    /// <summary>
    /// Registers authoritative sessions, initialization, and startup services.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> is <see langword="null"/>.
    /// </exception>
    internal static IServiceCollection ConfigureAsMaster(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services
            .AddStartups()
            .AddContexts()

            .AddKeyedScoped<
                IMatchSessionFactory,
                MatchSessionFactory<MasterMatch>>("scoped")

            .AddScoped<IMatchDescriptionsCreator, MatchDescriptionsCreator>()

            .AddScoped<IMatchInitializer, MatchInitializer>();
    }

    private static IServiceCollection AddStartups(this IServiceCollection services) =>
        services
            .AddScoped<IApplicationStarter, ApplicationStarter>()

            .AddScoped<IStartupService, TemplatesStartupService>()
            .AddScoped<IStartupService, DecksStartupService>();

    private static IServiceCollection AddContexts(this IServiceCollection services) =>
        services
            .AddKeyedScoped<
                IMatchContextAccessor<IMatchSnapshotContext>,
                MasterSnapshotContextAccessor>("scoped")

            .AddKeyedScoped<
                IMatchContextAccessor<IGameProfileContext>,
                MasterGameProfileContextAccessor>("scoped")

            .AddKeyedScoped<
                IMatchContextAccessor<IRestorationContext>,
                MasterRestorationContextAccessor>("scoped");
}
