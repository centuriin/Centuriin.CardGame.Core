using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores and retrieves entity templates by match type.
/// </summary>
public interface ITemplatesRepository
{
    /// <summary>
    /// Checks whether templates have been initialized for a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if templates have been initialized, otherwise
    /// <see langword="false"/>.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<bool> HasTemplatesAsync(
        GameTypeId gameTypeId, 
        CancellationToken token);

    /// <summary>
    /// Stores the initial entity templates for a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="templates">
    /// The entity templates to store for the match type.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="templates"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Templates have already been initialized for the match type.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task InitTemplatesAsync(
        GameTypeId gameTypeId,
        IEnumerable<TemplateBase> templates,
        CancellationToken token);

    /// <summary>
    /// Gets entity templates by match type and template type.
    /// </summary>
    /// <typeparam name="TTemplate">
    /// The concrete type of template to retrieve.
    /// </typeparam>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The requested entity templates.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Templates are missing for the match type or requested template type.
    /// </exception>
    public Task<IReadOnlyCollection<TTemplate>> GetTemplatesAsync<TTemplate>(
        GameTypeId gameTypeId,
        CancellationToken token)
        where TTemplate : TemplateBase;
}