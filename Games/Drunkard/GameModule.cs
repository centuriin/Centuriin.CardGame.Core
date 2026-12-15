using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Drunkard.Initialization;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Configures Drunkard dependencies, initialization, and game rules.
/// </summary>
public sealed class GameModule : IGameModule
{
    /// <inheritdoc/>
    public string Key => "drunkard";

    /// <inheritdoc/>
    public IGameProfile GameProfile { get; } = new GameProfile();

    /// <inheritdoc/>
    public IStartupProfile StartupProfile { get; } = new StartupProfile();

    /// <inheritdoc/>
    public void Configure(IConfigurableModuleDependencies dependencies)
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        dependencies.AddMatchDescriptionFactory<MatchDescriptionFactory>();
    }

    /// <inheritdoc/>
    public void Configure(IConfigurableEntityInitializers initializers)
    {
        ArgumentNullException.ThrowIfNull(initializers);

        _ = initializers
            .Add<DefaultPlayersInitializer>()
            .Add<BankInitializer>()
            .Add<DefaultZonesInitializer>()
            .Add<DeckInitializer>();
    }
}
