using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

public interface ITemplatesRepository
{
    public Task<bool> HasTemplatesAsync(
        GameTypeId gameTypeId, 
        CancellationToken token);

    public Task InitTemplatesAsync(
        GameTypeId gameTypeId,
        IEnumerable<TemplateBase> templates,
        CancellationToken token);

    /// <summary>
    /// Retrieves the templates associated with a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The identifier of the match type.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The requested entity templates.
    /// </returns>
    public Task<IReadOnlyCollection<TTemplate>> GetTemplatesAsync<TTemplate>(
        GameTypeId gameTypeId,
        CancellationToken token)
        where TTemplate : TemplateBase;
}