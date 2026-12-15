using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;

/// <summary>
/// Populates each owner's deck zone from card templates.
/// </summary>
public sealed class DefaultDecksInitializer : IEntityInitializer
{
    private readonly IDecksRepository _decksRepository;
    private readonly IEntityFactory<Card, CardTemplate> _factory;

    /// <summary>
    /// Creates a <see cref="DefaultDecksInitializer"/>.
    /// </summary>
    /// <param name="decksRepository">
    /// The deck repository.
    /// </param>
    /// <param name="factory">
    /// The card factory.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="decksRepository"/> or <paramref name="factory"/> is
    /// <see langword="null"/>.
    /// </exception>
    public DefaultDecksInitializer(
        IDecksRepository decksRepository,
        IEntityFactory<Card, CardTemplate> factory)
    {
        ArgumentNullException.ThrowIfNull(decksRepository);
        _decksRepository = decksRepository;

        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(context);

        token.ThrowIfCancellationRequested();

        var result = new List<Card>();

        var deckZones = context.Entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role == ZoneRole.Deck);

        foreach (var zone in deckZones)
        {
            var ownerId = zone.Get<OwnerComponent>().CurrentOwnerId;

            var deckTemplates = await _decksRepository.GetDeckAsync(
                description.GameTypeId,
                context.Entities
                    .Get<Player>(ownerId)
                    .Get<PlayerIdentifierComponent>()
                    .PlayerId,
                token);

            var cards = _factory.Create(deckTemplates)
                .Select(x => x.Set(
                    new ZoneComponent(zone.Id),
                    new OwnerComponent(ownerId)))
                .Select(x => x.Entity);

            result.AddRange(cards);
        }

        return result;
    }
}
