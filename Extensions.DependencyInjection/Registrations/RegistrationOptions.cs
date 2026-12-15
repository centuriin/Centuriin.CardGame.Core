using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Holds the settings used to register card game application services.
/// </summary>
public sealed class RegistrationOptions
{
    /// <summary>
    /// Gets or sets whether to register services for authoritative matches.
    /// </summary>
    public bool IsMaster { get; set; }

    /// <summary>
    /// Gets or sets the modules by match type.
    /// </summary>
    public IEnumerable<KeyValuePair<GameTypeId, IGameModule>> Modules { get; set; } = [];

    internal RegistrationOptions() { }
}