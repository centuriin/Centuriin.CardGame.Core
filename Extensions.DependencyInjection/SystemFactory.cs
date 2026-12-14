using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Models.ECS;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates match systems through the current service provider.
/// </summary>
internal sealed class SystemFactory : ISystemFactory
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a <see cref="SystemFactory"/>.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider for dependencies.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceProvider"/> is <see langword="null"/>.
    /// </exception>
    public SystemFactory(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public TSystem Create<TSystem>()
        where TSystem : ISystem
        => ActivatorUtilities.CreateInstance<TSystem>(_serviceProvider);
}