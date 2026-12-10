using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

public sealed class RegistrationOptionsBuilder
{
    private RegistrationOptions _options = new();

    internal RegistrationOptionsBuilder() { }

    public RegistrationOptionsBuilder SetIsMaster(bool isMaster)
    {
        _options.IsMaster = isMaster;
        return this;
    }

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
