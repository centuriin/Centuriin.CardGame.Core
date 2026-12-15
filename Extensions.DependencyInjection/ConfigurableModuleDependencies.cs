using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Registers ordinary dependencies and the module's keyed description factory.
/// </summary>
internal sealed class ConfigurableModuleDependencies : IConfigurableModuleDependencies
{
    private readonly IServiceCollection _services;
    private readonly string _moduleKey;

    public bool HasMatchDescriptionFactory { get; private set; }

    public ConfigurableModuleDependencies(IServiceCollection services, string moduleKey)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;

        ArgumentNullException.ThrowIfNull(moduleKey);
        _moduleKey = moduleKey;
    }

    /// <inheritdoc/>
    public IConfigurableModuleDependencies Add<TDependency>()
        where TDependency : class
        => Add<TDependency, TDependency>();

    /// <inheritdoc/>
    public IConfigurableModuleDependencies Add<TService, TImplementation>()
        where TService : class
        where TImplementation : class, TService
    {
        if (typeof(IEntityInitializer).IsAssignableFrom(typeof(TImplementation)))
        {
            throw new InvalidOperationException("Declare entity initializers through IConfigurableEntityInitializers.");
        }

        _services.AddScoped<TService, TImplementation>();
        return this;
    }

    /// <inheritdoc/>
    public IConfigurableModuleDependencies AddMatchDescriptionFactory<TFactory>()
        where TFactory : MatchDescriptionFactoryBase
    {
        if (HasMatchDescriptionFactory)
        {
            throw new InvalidOperationException(
                $"Module '{_moduleKey}' already declared a match description factory.");
        }

        _services.AddKeyedScoped<IMatchDescriptionFactory, TFactory>(_moduleKey);
        HasMatchDescriptionFactory = true;

        return this;
    }
}
