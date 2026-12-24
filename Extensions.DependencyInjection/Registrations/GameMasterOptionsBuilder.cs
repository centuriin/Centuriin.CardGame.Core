using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Configures authoritative matches.
/// </summary>
public sealed class GameMasterOptionsBuilder : 
    GameOptionsBuilderBase<GameMasterOptionsBuilder>
{
    internal GameMasterOptionsBuilder(IServiceCollection services)
        : base(services)
    {
    }
}
