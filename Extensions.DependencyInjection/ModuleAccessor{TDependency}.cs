using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Resolves keyed dependencies using the registered game module's key.
/// </summary>
/// <typeparam name="TDependency">
/// The match-specific dependency type to resolve.
/// </typeparam>
internal sealed class ModuleAccessor<TDependency> : IModulable<TDependency>
    where TDependency : notnull
{
    private readonly IGameModulesCache _profilesCache;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a <see cref="ModuleAccessor{TDependency}"/>.
    /// </summary>
    /// <param name="profilesRepository">
    /// The cache used to resolve the module for a match type.
    /// </param>
    /// <param name="serviceProvider">
    /// The service provider for dependencies.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="profilesRepository"/> or <paramref name="serviceProvider"/> is
    /// <see langword="null"/>.
    /// </exception>
    public ModuleAccessor(
        IGameModulesCache profilesRepository,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(profilesRepository);
        _profilesCache = profilesRepository;

        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public async ValueTask<TDependency> ResolveSingleAsync(
        GameTypeId gameTypeId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var profile = await _profilesCache.GetModuleAsync(
            gameTypeId,
            token);

        return _serviceProvider.GetRequiredKeyedService<TDependency>(profile.Key);
    }

    /// <inheritdoc/>
    public async ValueTask<IEnumerable<TDependency>> ResolveCollectionAsync(
        GameTypeId gameTypeId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var profile = await _profilesCache.GetModuleAsync(
            gameTypeId,
            token);

        return _serviceProvider.GetKeyedServices<TDependency>(profile.Key);
    }
}
