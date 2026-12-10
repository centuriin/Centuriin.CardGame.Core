using Centuriin.CardGame.Core.Application.Context.Replica;
using Centuriin.CardGame.Core.Engine.Context;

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
            .AddKeyedScoped(
                typeof(IGameContextAccessor<>),
                "scoped",
                typeof(ReplicaContextAccessor<>));
    }
}