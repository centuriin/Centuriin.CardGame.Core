using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class GameSessionIntegrationTests
{
    [Fact(DisplayName = "Starting a match deals every card into two ordered hands.")]
    [Trait("Category", "Integration")]
    public async Task CanDealDeckEvenlyAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = new GameSessionTestMatch([CardRank.Six, CardRank.Seven, CardRank.King, CardRank.Ace]);

        // Act
        using var session = await match.StartAsync(token);

        // Assert
        var deals = match.TakeNotification<GameRunningEvent>().InitialEventsBatch.OfType<CardDealtEvent>().ToArray();
        deals.Select(deal => deal.CardId).Should().BeEquivalentTo(match.Entities.Query<Card>().Select(card => card.Id));

        var players = match.Players.ToArray();
        players.Should().HaveCount(2);
        foreach (var player in players)
        {
            var hand = match.GetHand(player);
            var handDeals = deals.Where(deal => deal.NewZoneId == hand).ToArray();
            var handCards = match.GetCards(hand).ToArray();

            handDeals.Select(deal => deal.Position).Should().Equal(0, 1);
            handCards.Select(card => (card.Id, card.Get<PositionComponent>().Position))
                .Should().Equal(handDeals.Select(deal => (deal.CardId, deal.Position)));
            handCards.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == player);
        }
    }

    [Fact(DisplayName = "Playing out of turn declines the command at the current game version.")]
    [Trait("Category", "Integration")]
    public async Task CannotPlayOutOfTurnAsync()
    {
        // Arrange



        var token = TestContext.Current.CancellationToken;
        using var match = new GameSessionTestMatch([CardRank.Six, CardRank.Seven, CardRank.King, CardRank.Ace]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var outOfTurn = match.PlayAs(second);

        // Act
        await session.ExecuteAsync(outOfTurn, token);

        // Assert
        var declined = match.TakeNotification<GameCommandDeclinedEvent>();
        declined.Command.Should().Be(outOfTurn);
        declined.GameVersion.Should().Be(running.GameVersion);
    }

    [Fact(DisplayName = "The opening play moves the first card to the table and passes the turn to the opponent.")]
    [Trait("Category", "Integration")]
    public async Task CanOpenBattleAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = new GameSessionTestMatch([CardRank.Six, CardRank.Seven, CardRank.King, CardRank.Ace]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var hand = match.GetHand(first);
        var table = match.GetSlot(first, SlotTemplates.Table);
        var handCards = match.GetCards(hand).ToArray();
        var openingCard = handCards[0].Id;
        var remainingCard = handCards[1].Id;

        // Act
        await session.ExecuteAsync(match.PlayAs(first), token);

        // Assert
        var opening = match.TakeBatch();
        opening.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(session.GameId, first, openingCard, table));
        opening.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(session.GameId, second));
        opening.OfType<BattleDisputedEvent>().Should().BeEmpty();
        opening.OfType<BattleResolvedEvent>().Should().BeEmpty();

        match.GetCards(table).Select(card => card.Id).Should().Equal(openingCard);
        match.GetCards(hand).Select(card => card.Id).Should().Equal(remainingCard);
    }

    [Fact(DisplayName = "The higher card takes both played cards and the next battle starts with the remaining hand.")]
    [Trait("Category", "Integration")]
    public async Task CanResolveBattleAndContinueAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = new GameSessionTestMatch([CardRank.Six, CardRank.Seven, CardRank.King, CardRank.Ace]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var firstHand = match.GetCards(match.GetHand(first)).ToArray();
        var openingCard = firstHand[0];
        var closingCard = match.GetCards(match.GetHand(second)).First();
        var remainingCard = firstHand[1].Id;
        var firstTable = match.GetSlot(first, SlotTemplates.Table);
        var secondTable = match.GetSlot(second, SlotTemplates.Table);

        // The deck is shuffled at startup, so the two dealt cards determine the expected winner.
        var (winner, loser) = openingCard.Get<RankComponent>().Rank > closingCard.Get<RankComponent>().Rank
            ? (first, second)
            : (second, first);
        var winnerDiscard = match.GetSlot(winner, SlotTemplates.Discard);

        await session.ExecuteAsync(match.PlayAs(first), token);
        _ = match.TakeBatch();

        // Act
        await session.ExecuteAsync(match.PlayAs(second), token);

        // Assert
        var battle = match.TakeBatch();
        battle.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(session.GameId, second, closingCard.Id, secondTable));
        battle.OfType<BattleDisputedEvent>().Should().BeEmpty();
        battle.OfType<BattleResolvedEvent>().Should().ContainSingle()
            .Which.Should().Be(
                new BattleResolvedEvent(session.GameId, openingCard.Id, closingCard.Id, winner, loser, winnerDiscard, 0));
        battle.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(session.GameId, first));
        battle.OfType<GameWonEvent>().Should().BeEmpty();

        var discarded = match.GetCards(winnerDiscard).ToArray();
        discarded.Select(card => (card.Id, card.Get<PositionComponent>().Position))
            .Should().Equal((openingCard.Id, 0), (closingCard.Id, 1));
        discarded.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == winner);
        match.GetCards(firstTable).Should().BeEmpty();
        match.GetCards(secondTable).Should().BeEmpty();

        // Act
        await session.ExecuteAsync(match.PlayAs(first), token);

        // Assert
        var nextPlay = match.TakeBatch();
        nextPlay.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(session.GameId, first, remainingCard, firstTable));
    }

    [Theory(DisplayName = "A tie keeps the cards on the table and returns the turn to the opening player.")]
    [Trait("Category", "Integration")]
    [InlineData(DeckType.Deck36)]
    [InlineData(DeckType.Deck52)]
    public async Task CanContinueTiedBattleAsync(DeckType deckType)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = GameSessionTestMatch.CreateWithFixedDeal(
            [CardRank.Seven, CardRank.Seven, CardRank.Queen, CardRank.King],
            deckType);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var openingCard = match.GetCards(match.GetHand(first)).First().Id;
        var closingCard = match.GetCards(match.GetHand(second)).First().Id;
        var firstTable = match.GetSlot(first, SlotTemplates.Table);
        var secondTable = match.GetSlot(second, SlotTemplates.Table);

        await session.ExecuteAsync(match.PlayAs(first), token);
        _ = match.TakeBatch();

        // Act
        await session.ExecuteAsync(match.PlayAs(second), token);

        // Assert
        var tie = match.TakeBatch();
        tie.Events.Should().Equal(
            new PlayCardEvent(session.GameId, match.PlayAs(second).Actor),
            new CardPlayedEvent(session.GameId, second, closingCard, secondTable),
            new BattleDisputedEvent(session.GameId, openingCard, closingCard),
            new TurnEndedEvent(session.GameId, second),
            new TurnStartedEvent(session.GameId, first));

        match.GetCards(firstTable).Select(card => card.Id).Should().Equal(openingCard);
        match.GetCards(secondTable).Select(card => card.Id).Should().Equal(closingCard);
    }

    [Theory(DisplayName = "Repeated ties build the same winning bank in current and legacy replays.")]
    [Trait("Category", "Integration")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CanResolveAndReplayRepeatedTiesAsync(bool includeDisputeEvents)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = GameSessionTestMatch.CreateWithFixedDeal(
            [CardRank.Seven, CardRank.Seven, CardRank.Nine, CardRank.Nine, CardRank.Queen, CardRank.King]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var firstCards = match.GetCards(match.GetHand(first)).Select(card => card.Id).ToArray();
        var secondCards = match.GetCards(match.GetHand(second)).Select(card => card.Id).ToArray();
        var firstTable = match.GetSlot(first, SlotTemplates.Table);
        var secondTable = match.GetSlot(second, SlotTemplates.Table);
        var discard = match.GetSlot(second, SlotTemplates.Discard);
        var replica = await match.CreateReplayAsync(token);
        replica.Apply(running.InitialEventsBatch);

        // Act
        for (var pair = 0; pair < 3; pair++)
        {
            await session.ExecuteAsync(match.PlayAs(first), token);
            var opening = match.TakeBatch();
            replica.Apply(opening);

            opening.Events.Should().Equal(
                new PlayCardEvent(session.GameId, match.PlayAs(first).Actor),
                new CardPlayedEvent(session.GameId, first, firstCards[pair], firstTable, pair),
                new TurnEndedEvent(session.GameId, first),
                new TurnStartedEvent(session.GameId, second));
            replica.State.TurnAutomat.ActivePlayer.Should().Be(second);

            await session.ExecuteAsync(match.PlayAs(second), token);
            var closing = match.TakeBatch();
            replica.Apply(includeDisputeEvents ? closing : CreateLegacyBatch(closing));

            closing.OfType<CardPlayedEvent>().Should().ContainSingle()
                .Which.Should().Be(new CardPlayedEvent(session.GameId, second, secondCards[pair], secondTable, pair));
            if (pair < 2)
            {
                closing.Events.Should().Equal(
                    new PlayCardEvent(session.GameId, match.PlayAs(second).Actor),
                    new CardPlayedEvent(session.GameId, second, secondCards[pair], secondTable, pair),
                    new BattleDisputedEvent(session.GameId, firstCards[pair], secondCards[pair]),
                    new TurnEndedEvent(session.GameId, second),
                    new TurnStartedEvent(session.GameId, first));
                closing.OfType<BattleResolvedEvent>().Should().BeEmpty();
                closing.OfType<TurnStartedEvent>().Should().ContainSingle()
                    .Which.Should().Be(new TurnStartedEvent(session.GameId, first));
                replica.State.TurnAutomat.ActivePlayer.Should().Be(first);
                match.GetCards(firstTable).Select(card => card.Id).Should().Equal(firstCards.Take(pair + 1));
                match.GetCards(secondTable).Select(card => card.Id).Should().Equal(secondCards.Take(pair + 1));
                replica.State.Entities.Get<Card>(firstCards[pair]).Get<PositionComponent>().Position.Should().Be(pair);
                replica.State.Entities.Get<Card>(secondCards[pair]).Get<PositionComponent>().Position.Should().Be(pair);
            }
            else
            {
                closing.OfType<GameWonEvent>().Should().ContainSingle()
                    .Which.Should().Be(new GameWonEvent(session.GameId, second));
                closing.OfType<TurnStartedEvent>().Should().BeEmpty();
            }
        }

        // Assert
        (EntityId, int)[] expected =
        [
            (firstCards[0], 0),
            (secondCards[0], 1),
            (firstCards[1], 2),
            (secondCards[1], 3),
            (firstCards[2], 4),
            (secondCards[2], 5)
        ];
        var awarded = match.GetCards(discard).ToArray();
        awarded.Select(card => (card.Id, card.Get<PositionComponent>().Position)).Should().Equal(expected);
        awarded.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == second);
        match.GetCards(firstTable).Should().BeEmpty();
        match.GetCards(secondTable).Should().BeEmpty();

        replica.State.Entities.Query<Card>()
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => (card.Id, card.Get<PositionComponent>().Position)).Should().Equal(expected);
        replica.State.Entities.Query<Card>().Should().OnlyContain(card =>
            card.Get<ZoneComponent>().CurrentZoneId == discard && card.Get<OwnerComponent>().CurrentOwnerId == second);
        replica.State.TurnAutomat.ActivePlayer.Should().Be(second);
        replica.State.Status.Should().Be(GameStatus.Finished);
    }

    [Fact(DisplayName = "An empty hand refills from discard after a tied pair so the dispute continues.")]
    [Trait("Category", "Integration")]
    public async Task CanContinueDisputeFromDiscardAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = GameSessionTestMatch.CreateWithFixedDeal(
            [CardRank.Six, CardRank.Ace, CardRank.Seven, CardRank.Seven, CardRank.Queen]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var secondHand = match.GetHand(second);
        var secondDiscard = match.GetSlot(second, SlotTemplates.Discard);

        var replica = await match.CreateReplayAsync(token);
        replica.Apply(running.InitialEventsBatch);

        await session.ExecuteAsync(match.PlayAs(first), token);
        replica.Apply(match.TakeBatch());
        await session.ExecuteAsync(match.PlayAs(second), token);
        replica.Apply(match.TakeBatch());

        var discarded = match.GetCards(secondDiscard).Select(card => card.Id).ToArray();
        discarded.Should().HaveCount(2);
        match.GetCards(secondHand).Should().ContainSingle();

        // Act
        await session.ExecuteAsync(match.PlayAs(first), token);
        replica.Apply(match.TakeBatch());
        await session.ExecuteAsync(match.PlayAs(second), token);

        var tie = match.TakeBatch();
        replica.Apply(CreateLegacyBatch(tie));

        // Assert
        tie.Events
            .Select(@event => @event.GetType())
            .Should()
            .Equal(
                typeof(PlayCardEvent),
                typeof(CardPlayedEvent),
                typeof(BattleDisputedEvent),
                typeof(TurnEndedEvent),
                typeof(HandRefilledEvent),
                typeof(TurnStartedEvent));
        tie.OfType<BattleResolvedEvent>().Should().BeEmpty();
        tie.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(session.GameId, first));

        var refill = tie
            .OfType<HandRefilledEvent>()
            .Should()
            .ContainSingle()
            .Which;
        refill.GameId.Should().Be(session.GameId);
        refill.HandId.Should().Be(secondHand);
        refill.CardIds.Should().Equal(discarded);

        match.GetCards(secondHand).Select(card => card.Id).Should().Equal(discarded);
        match.GetCards(secondDiscard).Should().BeEmpty();

        var replayedCards = replica.State.Entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == secondHand)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => (card.Id, card.Get<PositionComponent>().Position));

        replayedCards.Should().Equal((discarded[0], 0), (discarded[1], 1));
        replica.State.Entities
            .Query<Card>()
            .Should()
            .NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == secondDiscard);
        replica.State.TurnAutomat.ActivePlayer.Should().Be(first);
        replica.State.Status.Should().Be(GameStatus.Running);

        await session.ExecuteAsync(match.PlayAs(first), token);
        _ = match.TakeBatch();
        await session.ExecuteAsync(match.PlayAs(second), token);
        match.TakeBatch().OfType<CardPlayedEvent>().Should().ContainSingle().Which.CardId.Should().Be(discarded[0]);
    }

    [Fact(DisplayName = "The last player with cards takes a tied bank and wins without another turn.")]
    [Trait("Category", "Integration")]
    public async Task CanWinDisputeWhenOpponentRunsOutAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = GameSessionTestMatch.CreateWithFixedDeal(
            [CardRank.Seven, CardRank.Seven, CardRank.Nine, CardRank.Nine, CardRank.Queen]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var firstCards = match.GetCards(match.GetHand(first)).Select(card => card.Id).ToArray();
        var secondCards = match.GetCards(match.GetHand(second)).Select(card => card.Id).ToArray();
        var secondTable = match.GetSlot(second, SlotTemplates.Table);
        var discard = match.GetSlot(first, SlotTemplates.Discard);

        await session.ExecuteAsync(match.PlayAs(first), token);
        _ = match.TakeBatch();
        await session.ExecuteAsync(match.PlayAs(second), token);
        _ = match.TakeBatch();
        await session.ExecuteAsync(match.PlayAs(first), token);
        _ = match.TakeBatch();

        // Act
        await session.ExecuteAsync(match.PlayAs(second), token);

        // Assert
        var win = match.TakeBatch();
        win.Events.Should().Equal(
            new PlayCardEvent(session.GameId, match.PlayAs(second).Actor),
            new CardPlayedEvent(session.GameId, second, secondCards[1], secondTable, 1),
            new BattleDisputedEvent(session.GameId, firstCards[1], secondCards[1]),
            new BattleResolvedEvent(
                session.GameId,
                firstCards[1],
                secondCards[1],
                first,
                second,
                discard,
                0),
            new GameWonEvent(session.GameId, first));
        win.OfType<GameWonEvent>().Should().ContainSingle()
            .Which.Should().Be(new GameWonEvent(session.GameId, first));
        win.OfType<TurnEndedEvent>().Should().BeEmpty();
        win.OfType<TurnStartedEvent>().Should().BeEmpty();
        match.GetCards(discard).Select(card => card.Id)
            .Should().Equal(firstCards[0], secondCards[0], firstCards[1], secondCards[1]);
        match.Entities.Query<Card>().Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == first);
    }

    [Fact(DisplayName = "A tie without cards left ends in a draw and replay leaves the cards on the table.")]
    [Trait("Category", "Integration")]
    public async Task CanReplayDrawWhenBothPlayersRunOutAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = GameSessionTestMatch.CreateWithFixedDeal([CardRank.Seven, CardRank.Seven]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        var firstTable = match.GetSlot(first, SlotTemplates.Table);
        var secondTable = match.GetSlot(second, SlotTemplates.Table);
        var firstCard = match.GetCards(match.GetHand(first)).Single().Id;
        var secondCard = match.GetCards(match.GetHand(second)).Single().Id;
        var replica = await match.CreateReplayAsync(token);
        replica.Apply(running.InitialEventsBatch);

        await session.ExecuteAsync(match.PlayAs(first), token);
        replica.Apply(match.TakeBatch());

        // Act
        await session.ExecuteAsync(match.PlayAs(second), token);
        var draw = match.TakeBatch();
        replica.Apply(draw);

        // Assert
        draw.Events.Should().Equal(
            new PlayCardEvent(session.GameId, match.PlayAs(second).Actor),
            new CardPlayedEvent(session.GameId, second, secondCard, secondTable),
            new BattleDisputedEvent(session.GameId, firstCard, secondCard),
            new GameDrawnEvent(session.GameId));
        match.GetCards(firstTable).Select(card => card.Id).Should().Equal(firstCard);
        match.GetCards(secondTable).Select(card => card.Id).Should().Equal(secondCard);
        replica.State.Entities.Get<Card>(firstCard).Get<ZoneComponent>().CurrentZoneId.Should().Be(firstTable);
        replica.State.Entities.Get<Card>(secondCard).Get<ZoneComponent>().CurrentZoneId.Should().Be(secondTable);
        replica.State.Status.Should().Be(GameStatus.Finished);
    }

    [Fact(DisplayName = "The ace wins a two-card match regardless of who plays first.")]
    [Trait("Category", "Integration")]
    public async Task CanWinFinalBattleAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        using var match = new GameSessionTestMatch([CardRank.Six, CardRank.Ace]);
        using var session = await match.StartAsync(token);

        var running = match.TakeNotification<GameRunningEvent>();
        
        var first = running.InitialEventsBatch.OfType<TurnStartedEvent>().Single().PlayerId;
        var second = match.Players.Single(player => player != first);
        
        var cards = match.Entities.Query<Card>().ToArray();
        var ace = cards.Single(card => card.Get<RankComponent>().Rank == CardRank.Ace);
        var six = cards.Single(card => card.Get<RankComponent>().Rank == CardRank.Six);
        
        var winner = ace.Get<OwnerComponent>().CurrentOwnerId;
        var loser = six.Get<OwnerComponent>().CurrentOwnerId;

        var openingCard = first == winner ? ace.Id : six.Id;
        var closingCard = first == winner ? six.Id : ace.Id;
        
        var firstTable = match.GetSlot(first, SlotTemplates.Table);
        var secondTable = match.GetSlot(second, SlotTemplates.Table);
        
        var winnerDiscard = match.GetSlot(winner, SlotTemplates.Discard);
        
        var reply = match.PlayAs(second);

        // Act
        await session.ExecuteAsync(match.PlayAs(first), token);
        var opening = match.TakeBatch();

        await session.ExecuteAsync(reply, token);

        // Assert
        opening.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(session.GameId, first, openingCard, firstTable));
        opening.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(session.GameId, second));
        opening.OfType<GameWonEvent>().Should().BeEmpty();

        match.TakeBatch().Events.Should().Equal(
            new PlayCardEvent(session.GameId, reply.Actor),
            new CardPlayedEvent(session.GameId, second, closingCard, secondTable),
            new BattleResolvedEvent(session.GameId, openingCard, closingCard, winner, loser, winnerDiscard, 0),
            new GameWonEvent(session.GameId, winner));

        match.GetCards(winnerDiscard).Select(card => (card.Id, card.Get<PositionComponent>().Position))
            .Should().Equal((openingCard, 0), (closingCard, 1));
        match.Entities.Query<Card>().Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == winner);
    }

    private static IGameEventsBatch CreateLegacyBatch(IGameEventsBatch batch)
    {
        var events = batch.Events
            .Where(@event => @event is not BattleDisputedEvent)
            .ToArray();

        var legacyBatch = new Mock<IGameEventsBatch>(MockBehavior.Strict);
        legacyBatch.SetupGet(x => x.GameVersion)
            .Returns(batch.GameVersion);
        legacyBatch.SetupGet(x => x.Events)
            .Returns(events);
        legacyBatch.Setup(x => x.GetEnumerator())
            .Returns(() => ((IEnumerable<IGameEvent>)events).GetEnumerator());

        return legacyBatch.Object;
    }
}
