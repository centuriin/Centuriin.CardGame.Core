using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Configures card game application service registrations.
/// </summary>
public sealed class RegistrationOptionsBuilder
{
    private RegistrationOptions _options = new();

    internal RegistrationOptionsBuilder() { }

    /// <summary>
    /// Selects authoritative or replica mode for the application.
    /// </summary>
    /// <param name="isMaster">
    /// <see langword="true"/> for authoritative matches or
    /// <see langword="false"/> for replicas.
    /// </param>
    /// <returns>
    /// This builder.
    /// </returns>
    public RegistrationOptionsBuilder SetIsMaster(bool isMaster)
    {
        _options.IsMaster = isMaster;
        return this;
    }

    /// <summary>
    /// Sets the game modules to register with the application.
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
    public RegistrationOptionsBuilder SetModules(
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        _options.Modules = modules;

        return this;
    }

    internal RegistrationOptions Build()
    {
        var result = _options;

        _options = new RegistrationOptions();

        return result;
    }
}
