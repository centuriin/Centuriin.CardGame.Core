using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

/// <summary>
/// Resolves modules associated with the host's match types.
/// </summary>
public interface IGameModulesCache
{
    /// <summary>
    /// Gets the host's module for a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The module assigned to the selected match type.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The match type has no registered module.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IGameModule> GetModuleAsync(
        GameTypeId gameTypeId,
        CancellationToken token);

    /// <summary>
    /// Retrieves all match types and their registered modules.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The registered modules by match type.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IEnumerable<KeyValuePair<GameTypeId, IGameModule>>> GetAllAsync(
        CancellationToken token);
}
