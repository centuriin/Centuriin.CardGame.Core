using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates command rules through the current service provider.
/// </summary>
internal sealed class RuleFactory : ICommandRuleFactory
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a <see cref="RuleFactory"/>.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider for dependencies.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceProvider"/> is <see langword="null"/>.
    /// </exception>
    public RuleFactory(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public TRule Create<TRule>() where TRule : ICommandRule =>
        ActivatorUtilities.CreateInstance<TRule>(_serviceProvider);
}
