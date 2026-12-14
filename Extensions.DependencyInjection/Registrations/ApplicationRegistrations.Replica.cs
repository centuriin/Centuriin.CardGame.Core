using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Context.Replica;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    // Todo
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
                MatchSessionFactory<ReplicaMatch>>("scoped")

            .AddKeyedScoped(
                typeof(IMatchContextAccessor<>),
                "scoped",
                typeof(ReplicaContextAccessor<>));
    }
}