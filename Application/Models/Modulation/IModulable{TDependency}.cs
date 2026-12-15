using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Modulation;

/// <summary>
/// Resolves dependencies by match type.
/// </summary>
/// <typeparam name="TDependency">
/// The match-specific dependency type to resolve.
/// </typeparam>
public interface IModulable<TDependency>
    where TDependency : notnull
{
    /// <summary>
    /// Resolves a single dependency registered under the module's key.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type used to select the module.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The dependency registered for the selected module.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The game module or its keyed dependency is missing.
    /// </exception>
    public ValueTask<TDependency> ResolveSingleAsync(
        GameTypeId gameTypeId,
        CancellationToken token);

    /// <summary>
    /// Resolves all dependencies registered under the module's key.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type used to select the module.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The dependencies in registration order.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// No game module is registered for the match type.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IEnumerable<TDependency>> ResolveCollectionAsync(
        GameTypeId gameTypeId,
        CancellationToken token);
}
