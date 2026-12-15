using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;

/// <summary>
/// Creates player entities in match-description order.
/// </summary>
public sealed class DefaultPlayersInitializer : IEntityInitializer
{
    private readonly IEntityFactory<Player, PlayerTemplate> _factory;

    /// <summary>
    /// Creates a <see cref="DefaultPlayersInitializer"/>.
    /// </summary>
    /// <param name="factory">
    /// The factory used to create participant entities.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="factory"/> is <see langword="null"/>.
    /// </exception>
    public DefaultPlayersInitializer(IEntityFactory<Player, PlayerTemplate> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(context);

        token.ThrowIfCancellationRequested();

        var result = new List<Player>(description.PlayerIds.Count);

        foreach (var id in description.PlayerIds)
        {
            if (id == PlayerId.System)
            {
                result.Add(Player.System);
                continue;
            }

            result.AddRange(
                _factory.Create(PlayerTemplate.CreateDefault(id))
                    .Select(x => x.Entity));
        }

        return Task.FromResult<IReadOnlyCollection<EntityBase>>(result);
    }
}
