using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Context.Replica;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

public static partial class ApplicationRegistrations
{
    // Todo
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