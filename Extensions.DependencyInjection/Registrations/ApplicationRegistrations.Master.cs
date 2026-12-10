using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Context.Master;
using Centuriin.CardGame.Core.Application.Initialization;
using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Application.Modulation.Startup;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    internal static IServiceCollection ConfigureAsMaster(
        this IServiceCollection services,
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(modules);

        return services
            .AddStartups()
            .AddContexts()
            .AddModules(modules)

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
                MasterGameProfileContextAccessor>("scoped");

    private static IServiceCollection AddModules(
        this IServiceCollection services,
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        foreach (var (_, module) in modules)
        {
            module.Configure(new ConfigurableModuleDependencies(services));
            module.Configure(new ConfigurableEntityInitializers(services, module.Key));
        }

        return services
            .AddSingleton(modules)
            .AddScoped(typeof(IModulable<>), typeof(ModuleAccessor<>))
            .AddSingleton<IGameModulesCache, InMemoryGameModulesCache>();
    }
}