using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

namespace Centuriin.CardGame.Core.Drunkard.Initialization;

/// <summary>
/// Creates the bank entity that owns the shared deck.
/// </summary>
internal sealed class BankInitializer : IEntityInitializer
{
    /// <inheritdoc/>
    public Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(context);

        token.ThrowIfCancellationRequested();

        return Task.FromResult<IReadOnlyCollection<EntityBase>>([Player.System]);
    }
}
