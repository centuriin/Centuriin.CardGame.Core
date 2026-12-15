using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Drunkard.Initialization;

/// <summary>
/// Creates the selected deck and assigns card owners and zones.
/// </summary>
internal sealed class DeckInitializer : IEntityInitializer
{
    private readonly IDecksRepository _decksRepository;
    private readonly IEntityFactory<Card, CardTemplate> _factory;

    /// <summary>
    /// Creates a <see cref="DeckInitializer"/>.
    /// </summary>
    /// <param name="decksRepository">
    /// The repository supplying the full 52-card deck templates.
    /// </param>
    /// <param name="factory">
    /// The factory used to create the selected cards.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="decksRepository"/> or <paramref name="factory"/> is
    /// <see langword="null"/>.
    /// </exception>
    public DeckInitializer(
        IDecksRepository decksRepository,
        IEntityFactory<Card, CardTemplate> factory)
    {
        ArgumentNullException.ThrowIfNull(decksRepository);
        _decksRepository = decksRepository;

        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// The deck is missing or unsupported, or its zone or rank data is invalid.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="description"/> does not contain Drunkard settings.
    /// </exception>
    public async Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(context);

        token.ThrowIfCancellationRequested();

        if (description.GameSettings is not GameSettings settings)
        {
            throw new ArgumentException(
                "Drunkard match settings are required.",
                nameof(description));
        }

        var minimumRank = settings.DeckType switch
        {
            DeckType.Deck36 => CardRank.Six,
            DeckType.Deck52 => CardRank.Two,
            _ => throw new InvalidOperationException(
                $"Unsupported deck type {settings.DeckType}.")
        };

        var deckZone = context.Entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role == ZoneRole.Deck)
            .Single();

        var ownerId = deckZone.Get<OwnerComponent>().CurrentOwnerId;
        var playerId = context.Entities
            .Get<Player>(ownerId)
            .Get<PlayerIdentifierComponent>()
            .PlayerId;

        var deckTemplates = await _decksRepository.GetDeckAsync(
            description.GameTypeId,
            playerId,
            token);

        var selectedTemplates = deckTemplates
            .Where(template => template.Components.OfType<RankComponent>().Single().Rank >= minimumRank)
            .ToArray();

        var cards = _factory.Create(selectedTemplates)
            .Select(x => x.Set(
                new ZoneComponent(deckZone.Id),
                new OwnerComponent(ownerId)))
            .Select(x => x.Entity);

        return [.. cards];
    }
}
