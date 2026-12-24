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

    /// <summary>
    /// The service collection used to register additional dependencies.
    /// </summary>
    public IServiceCollection Services { get; }

    internal IReadOnlyDictionary<GameTypeId, IGameModule> Modules => _modules;

    private protected GameOptionsBuilderBase(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        Services = services;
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

    internal void Build() => _isBuilt = true;

    private protected void ThrowIfBuilt()
    {
        if (_isBuilt)
        {
            throw new InvalidOperationException("Builder already built.");
        }
    }
}
