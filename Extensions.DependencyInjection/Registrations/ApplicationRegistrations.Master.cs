using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Context.Master;
using Centuriin.CardGame.Core.Application.Initialization;
using Centuriin.CardGame.Core.Application.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    internal static IServiceCollection ConfigureAsMaster(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services
            .AddStartups()
            .AddContexts()

            .AddKeyedScoped<
                IGameSessionFactory,
                GameSessionFactory<MasterGame>>("scoped")

            .AddScoped<IGameDescriptionsCreator, GameDescriptionsCreator>()

            .AddScoped<IGameInitializer, GameInitializer>();
    }

    private static IServiceCollection AddStartups(this IServiceCollection services) =>
        services
            .AddScoped<IApplicationStarter, ApplicationStarter>()

            .AddScoped<IStartupService, TemplatesStartupService>()
            .AddScoped<IStartupService, DecksStartupService>();

    private static IServiceCollection AddContexts(this IServiceCollection services) =>
        services
            .AddKeyedScoped<
                IGameContextAccessor<IGameSnapshotContext>,
                MasterSnapshotContextAccessor>("scoped")

            .AddKeyedScoped<
                IGameContextAccessor<IGameProfileContext>,
                MasterGameProfileContextAccessor>("scoped")

            .AddKeyedScoped<
                IGameContextAccessor<IRestorationContext>,
                MasterRestorationContextAccessor>("scoped");
}
