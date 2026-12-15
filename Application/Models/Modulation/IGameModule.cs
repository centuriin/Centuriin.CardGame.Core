using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

namespace Centuriin.CardGame.Core.Application.Models.Modulation;

/// <summary>
/// Describes a match module and declares its dependencies.
/// </summary>
public interface IGameModule
{
    /// <summary>
    /// Gets the module's unique registration key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the engine profile of the module.
    /// </summary>
    public IGameProfile GameProfile { get; }

    /// <summary>
    /// Gets the module's startup templates and decks.
    /// </summary>
    public IStartupProfile StartupProfile { get; }

    /// <summary>
    /// Declares the module's scoped dependencies, including one description factory.
    /// </summary>
    /// <param name="dependencies">
    /// The dependency builder.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="dependencies"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The module declares multiple description factories or registers an entity
    /// initializer as an ordinary dependency.
    /// </exception>
    public void Configure(IConfigurableModuleDependencies dependencies);

    /// <summary>
    /// Declares the entity initializers in execution order.
    /// </summary>
    /// <param name="initializers">
    /// The initializer builder.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="initializers"/> is <see langword="null"/>.
    /// </exception>
    public void Configure(IConfigurableEntityInitializers initializers);
}
