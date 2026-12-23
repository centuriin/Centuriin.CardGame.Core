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
    /// Registers application services for authoritative matches or replicas.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setupBuilder">
    /// The options callback, or <see langword="null"/> for a replica without modules.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A module omitted its match description factory or declared it more than once.
    /// </exception>
    public static IServiceCollection AddCardGameApplication(
        this IServiceCollection services,
        Action<RegistrationOptionsBuilder>? setupBuilder = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var builder = new RegistrationOptionsBuilder();
        setupBuilder?.Invoke(builder);

        var options = builder.Build();

        services
            .AddModules(options.Modules)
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

        return options.IsMaster switch
        {
            true => services.ConfigureAsMaster(),
            false => services.ConfigureAsReplica()
        };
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
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        foreach (var (_, module) in modules)
        {
            var moduleKey = module.Key;
            var dependencies = new ConfigurableModuleDependencies(services, moduleKey);
            module.Configure(dependencies);

            if (!dependencies.HasMatchDescriptionFactory)
            {
                throw new InvalidOperationException(
                    $"Module '{moduleKey}' must declare a match description factory.");
            }

            module.Configure(new ConfigurableEntityInitializers(services, moduleKey));
        }

        return services
            .AddScoped(typeof(IModulable<>), typeof(ModuleAccessor<>))
            .AddSingleton(modules);
    }
}
