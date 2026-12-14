using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Hosting;

public sealed class GameHostBuilder
{
    private GameHostBuilderOptions _options = new();

    internal GameHostBuilder() { }

    public GameHostBuilder UseStorage(
        Func<IServiceCollection, IServiceCollection> useDelegate)
    {
        ArgumentNullException.ThrowIfNull(useDelegate);
        _options.UseStorage = useDelegate;

        return this;
    }

    public GameHostBuilder SetIsMaster(bool isMaster)
    {
        _options.IsMaster = isMaster;
        return this;
    }

    public GameHostBuilder SetModules(
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        _options.Modules = modules;

        return this;
    }

    internal GameHostBuilderOptions Build()
    {
        var result = _options;

        if (!result.IsValid())
        {
            throw new InvalidOperationException("Invalid options.");
        }

        _options = new GameHostBuilderOptions();

        return result;
    }
}
