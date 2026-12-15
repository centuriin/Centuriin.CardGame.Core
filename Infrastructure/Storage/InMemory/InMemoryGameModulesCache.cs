using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

/// <summary>
/// Stores the host's mapping from match types to module instances.
/// </summary>
public sealed class InMemoryGameModulesCache : IGameModulesCache
{
    private readonly Dictionary<GameTypeId, IGameModule> _gameModules;

    /// <summary>
    /// Creates an <see cref="InMemoryGameModulesCache"/>.
    /// </summary>
    /// <param name="modules">
    /// The match type mappings supplied by the host.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="modules"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Multiple modules are registered for the same match type.
    /// </exception>
    public InMemoryGameModulesCache(
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        _gameModules = new(modules);
    }

    /// <inheritdoc/>
    public ValueTask<IGameModule> GetModuleAsync(
        GameTypeId gameTypeId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_gameModules.TryGetValue(gameTypeId, out var module))
        {
            throw new InvalidOperationException(
                $"Game module for type {gameTypeId.Value} not found.");
        }

        return ValueTask.FromResult(module);
    }

    /// <inheritdoc/>
    public ValueTask<IEnumerable<KeyValuePair<GameTypeId, IGameModule>>> GetAllAsync(
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return ValueTask.FromResult<IEnumerable<KeyValuePair<GameTypeId, IGameModule>>>(
            _gameModules);
    }
}
