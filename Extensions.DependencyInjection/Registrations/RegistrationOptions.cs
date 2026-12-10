using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

public sealed class RegistrationOptions
{
    public bool IsMaster { get; set; }

    public IEnumerable<KeyValuePair<GameTypeId, IGameModule>> Modules { get; set; } = [];

    internal RegistrationOptions() { }
}