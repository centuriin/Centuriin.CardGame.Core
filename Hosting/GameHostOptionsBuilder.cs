using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Hosting;

/// <summary>
/// Configures a host's storage, authority, and modules.
/// </summary>
public sealed class GameHostOptionsBuilder
{
    private GameHostOptions _options = new();

    internal GameHostOptionsBuilder() { }

    /// <summary>
    /// Sets the callback that registers the host's storage services.
    /// </summary>
    /// <param name="useDelegate">
    /// The callback that configures and returns the service collection.
    /// </param>
    /// <returns>
    /// This builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="useDelegate"/> is <see langword="null"/>.
    /// </exception>
    public GameHostOptionsBuilder UseStorage(
        Func<IServiceCollection, IServiceCollection> useDelegate)
    {
        ArgumentNullException.ThrowIfNull(useDelegate);
        _options.UseStorage = useDelegate;

        return this;
    }

    /// <summary>
    /// Selects authoritative or replica mode for the host.
    /// </summary>
    /// <param name="isMaster">
    /// <see langword="true"/> for authoritative matches or
    /// <see langword="false"/> for replicas.
    /// </param>
    /// <returns>
    /// This builder.
    /// </returns>
    public GameHostOptionsBuilder SetIsMaster(bool isMaster)
    {
        _options.IsMaster = isMaster;
        return this;
    }

    /// <summary>
    /// Sets the game modules to register with the host.
    /// </summary>
    /// <param name="modules">
    /// The modules by match type.
    /// </param>
    /// <returns>
    /// This builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="modules"/> is <see langword="null"/>.
    /// </exception>
    public GameHostOptionsBuilder SetModules(
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        _options.Modules = modules;

        return this;
    }

    internal GameHostOptions Build()
    {
        var result = _options;

        if (!result.IsValid())
        {
            throw new InvalidOperationException("Invalid options.");
        }

        _options = new GameHostOptions();

        return result;
    }
}
