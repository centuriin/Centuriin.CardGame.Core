using System.Reflection;

using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Registers the services used to run card game matches.
/// </summary>
public static partial class ApplicationRegistrations
{
    /// <summary>
    /// Registers application services for authoritative matches.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures at least one local game module and any additional dependencies.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static IServiceCollection AddCardGameMasterApplication(
        this IServiceCollection services,
        Action<GameMasterOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        var builder = new GameMasterOptionsBuilder(services);
        setup(builder);
        builder.Build();

        return services.AddCardGameApplication(builder.Modules, isMaster: true);
    }

    /// <summary>
    /// Registers application services for match replicas.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures at least one local game module and any additional dependencies.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static IServiceCollection AddCardGameReplicaApplication(
        this IServiceCollection services,
        Action<GameReplicaOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        var builder = new GameReplicaOptionsBuilder(services);
        setup(builder);
        builder.Build();

        return services.AddCardGameApplication(builder.Modules, isMaster: false);
    }

    private static IServiceCollection AddCardGameApplication(
        this IServiceCollection services,
        IReadOnlyDictionary<GameTypeId, IGameModule> modules,
        bool isMaster)
    {
        if (modules.Count == 0)
        {
            throw new InvalidOperationException("At least one game module must be added.");
        }

        services
            .AddModules(modules, isMaster)
            .AddSingleton(
                typeof(IMatchContextAccessor<,>),
                typeof(ScopedGameContextAccessor<,>))

            .AddSingleton<IMatchSessionFactory, ScopedMatchSessionFactory>()

            .AddSingleton<IMatchSessionManager, MatchSessionManager>();

        // Close the session before notifying external handlers.
        services.Insert(
            0,
            ServiceDescriptor.Scoped<
                IApplicationHandler<MatchAbortedEvent>,
                MatchAbortedHandler>());

        services.AddApplicationDispatcher<IMatchApplicationEvent>(
            AppDomain.CurrentDomain.GetAssemblies());

        return isMaster
            ? services.ConfigureAsMaster()
            : services.ConfigureAsReplica();
    }

    private static IServiceCollection AddApplicationDispatcher<TEvent>(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        var modules = assemblies.Distinct().ToArray();

        var contracts = modules
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type =>
                type.IsClass
                && !type.IsAbstract
                && !type.ContainsGenericParameters
                && typeof(TEvent)
                    .IsAssignableFrom(type))
            .Select(type =>
                typeof(IApplicationHandler<>).MakeGenericType(type))
            .ToArray();

        services.Scan(scan => scan
            .FromAssemblies(modules)
            .AddClasses(classes => classes
                .AssignableTo(typeof(IApplicationHandler<>))
                .Where(type =>
                    !type.ContainsGenericParameters
                    && type != typeof(MatchAbortedHandler)
                    && type != typeof(MasterMatchAbortedHandler)))
            .As(handlerType => contracts.Where(
                contract => contract.IsAssignableFrom(handlerType)))
            .WithScopedLifetime());

        services.AddSingleton<
            IApplicationDispatcher<TEvent>,
            ApplicationDispatcher<TEvent>>();

        return services;
    }

    private static IServiceCollection AddModules(
        this IServiceCollection services,
        IReadOnlyDictionary<GameTypeId, IGameModule> modules,
        bool isMaster)
    {
        foreach (var module in modules.Values)
        {
            var moduleKey = module.Key;
            var dependencies = new ConfigurableModuleDependencies(
                services,
                moduleKey,
                registerMatchDescriptionFactory: isMaster);

            module.Configure(dependencies);

            if (!dependencies.HasMatchDescriptionFactory)
            {
                throw new InvalidOperationException(
                    $"Module '{moduleKey}' must declare a match description factory.");
            }

            if (isMaster)
            {
                module.Configure(new ConfigurableEntityInitializers(services, moduleKey));
            }
        }

        return services
            .AddScoped(typeof(IModulable<>), typeof(ModuleAccessor<>))
            .AddSingleton<IEnumerable<KeyValuePair<GameTypeId, IGameModule>>>(modules);
    }
}
