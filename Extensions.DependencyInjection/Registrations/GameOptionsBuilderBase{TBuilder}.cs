using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Configures game modules and application services for a host.
/// </summary>
/// <typeparam name="TBuilder">
/// The options builder for the selected role.
/// </typeparam>
public abstract class GameOptionsBuilderBase<TBuilder>
    where TBuilder : GameOptionsBuilderBase<TBuilder>
{
    private bool _isBuilt;
    private readonly Dictionary<GameTypeId, IGameModule> _modules = new();
    private readonly ApplicationHandlersBuilder _handlers;

    /// <summary>
    /// The service collection used to register additional dependencies.
    /// </summary>
    public IServiceCollection Services { get; }

    private protected GameOptionsBuilderBase(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        Services = services;

        _handlers = new(ThrowIfBuilt);
    }

    /// <summary>
    /// Registers a local game module.
    /// </summary>
    /// <param name="gameTypeId">
    /// The game type served by the module.
    /// </param>
    /// <param name="module">
    /// The module to register.
    /// </param>
    /// <returns>
    /// This options builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="module"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A module has already been added for <paramref name="gameTypeId"/>.
    /// </exception>
    public TBuilder AddModule(GameTypeId gameTypeId, IGameModule module)
    {
        ArgumentNullException.ThrowIfNull(module);

        ThrowIfBuilt();

        _modules.Add(gameTypeId, module);

        return (TBuilder)this;
    }

    /// <summary>
    /// Configures the host's application event subscriptions.
    /// </summary>
    /// <param name="setup">
    /// Configures subscriptions after the role and shared defaults.
    /// </param>
    /// <returns>
    /// This options builder.
    /// </returns>
    /// <remarks>
    /// Configure subscriptions here to have the dispatcher invoke them. Use
    /// <see cref="Services"/> to register dependencies for resolution through DI.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration is complete or <paramref name="setup"/> attempts an invalid
    /// subscription operation.
    /// </exception>
    public TBuilder ConfigureHandlers(Action<ApplicationHandlersBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        ThrowIfBuilt();

        setup(_handlers);

        return (TBuilder)this;
    }

    internal IServiceCollection Build(bool isMaster)
    {
        _isBuilt = true;

        Services.AddCardGameApplication(_modules, isMaster);
        _handlers.Register(Services);

        return Services;
    }

    private protected void ThrowIfBuilt()
    {
        if (_isBuilt)
        {
            throw new InvalidOperationException("Builder already built.");
        }
    }
}
