using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Registers the engine, application services, and game-scoped factories.
/// </summary>
public static class RegistrationRoot
{
    public static IServiceCollection AddCardGameCoreLegacy(
        this IServiceCollection services,
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(modules);

        return services
            .AddCardGameEngine()
            .AddCardGameApplication(builder => 
                builder
                    .SetIsMaster(true)
                    .SetModules(modules));
    }
}
