using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Configures match replicas.
/// </summary>
public sealed class GameReplicaOptionsBuilder : 
    GameOptionsBuilderBase<GameReplicaOptionsBuilder>
{
    internal GameReplicaOptionsBuilder(IServiceCollection services)
        : base(services)
    {
    }
}
