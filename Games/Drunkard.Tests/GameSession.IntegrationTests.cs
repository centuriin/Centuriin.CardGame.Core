using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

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
}
