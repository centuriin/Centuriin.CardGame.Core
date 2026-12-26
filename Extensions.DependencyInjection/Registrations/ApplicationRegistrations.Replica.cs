using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Logic.Context.Replica;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    /// <summary>
    /// Registers replica sessions and remote match context accessors.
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
    internal static IServiceCollection ConfigureAsReplica(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services
            .AddKeyedScoped<
                IMatchSessionFactory,
                MatchSessionFactory<ReplicaMatch>>(ServiceKeys.SCOPED)

            .AddKeyedScoped(
                typeof(IMatchContextAccessor<,>),
                ServiceKeys.SCOPED,
                typeof(ReplicaContextAccessor<,>));
    }

    internal static ApplicationHandlersBuilder AddReplicaHandlers(
        this ApplicationHandlersBuilder builder) =>
        builder
            .Add<MatchEngineFailedEvent, ReplicaMatchEngineFailedHandler>()
            .Add<MatchAbortedEvent, MatchSessionCloseHandler>();
}
