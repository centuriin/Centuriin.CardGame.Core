using System.Collections;
using System.Collections.Immutable;

using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class DrunkardIntegrationTests
{
    [Fact(DisplayName = "Starting a match deals the fixed deck into two ordered hands.")]
    [Trait("Category", "Integration")]
    public async Task CanDealDeckEvenlyAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        ImmutableArray<TestCard> deck =
        [
            new(new(14), CardRank.Six),
            new(new(11), CardRank.Seven),
            new(new(13), CardRank.King),
            new(new(12), CardRank.Ace)
        ];

        // Act
        using var match = await TestMatch.Builder.WithDeck(deck).BuildAsync(token);

        // Assert
        var handA = match.GetZoneId(TestMatch.PlayerA, TestZone.Hand);
        var handB = match.GetZoneId(TestMatch.PlayerB, TestZone.Hand);

        match.Startup.OfType<CardDealtEvent>().Should().Equal(
            new CardDealtEvent(match.Id, deck[0].Id, handA, 0),
            new CardDealtEvent(match.Id, deck[1].Id, handB, 0),
            new CardDealtEvent(match.Id, deck[2].Id, handA, 1),
            new CardDealtEvent(match.Id, deck[3].Id, handB, 1));
        match.State.Entities.Query<Card>().Should().HaveCount(4);
        AssertCards(match.GetCards(TestMatch.PlayerA, TestZone.Hand), TestMatch.PlayerA, [deck[0].Id, deck[2].Id]);
        AssertCards(match.GetCards(TestMatch.PlayerB, TestZone.Hand), TestMatch.PlayerB, [deck[1].Id, deck[3].Id]);
    }

    [Fact(DisplayName = "Playing out of turn rejects the command without advancing the version.")]
    [Trait("Category", "Integration")]
    public async Task CannotPlayOutOfTurnAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerWinsAfterTwoDisputes;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var version = match.Version;

        // Act
        var result = match.PlayAs(TestMatch.PlayerB);

        // Assert
        result.Should().BeOfType<RejectedResult>();
        result.MatchVersion.Should().Be(version);
        match.Version.Should().Be(version);
        match.State.TurnAutomat.ActivePlayer.Should().Be(TestMatch.PlayerA);
        match.GetCards(TestMatch.PlayerB, TestZone.Hand).Select(card => card.Id)
            .Should().Equal(scenario.HandB.Select(card => card.Id));
        match.GetCards(TestMatch.PlayerB, TestZone.Table).Should().BeEmpty();
    }

    [Fact(DisplayName = "The opening play moves the first card to the table and passes the turn.")]
    [Trait("Category", "Integration")]
    public async Task CanOpenBattleAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerWinsAfterTwoDisputes;
        var first = TestMatch.PlayerA;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var table = match.GetZoneId(first, TestZone.Table);
        var card = scenario.HandA[0].Id;

        // Act
        var opening = match.PlayNext();

        // Assert
        match.Startup.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(match.Id, first));
        match.Startup.OfType<CardDealtEvent>().Should().BeEmpty();
        opening.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(first)),
            new CardPlayedEvent(match.Id, first, card, table),
            new TurnEndedEvent(match.Id, first),
            new TurnStartedEvent(match.Id, second));

        match.State.TurnAutomat.ActivePlayer.Should().Be(second);
        AssertCards(match.GetCards(first, TestZone.Table), first, [card]);
        AssertCards(match.GetCards(first, TestZone.Hand), first, [scenario.HandA[1].Id, scenario.HandA[2].Id], 1);
    }

    [Fact(DisplayName = "The higher card takes the bank and the opening player starts the next battle.")]
    [Trait("Category", "Integration")]
    public async Task CanResolveBattleAndContinueAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerRefillsDuringDispute;
        var first = TestMatch.PlayerA;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var firstTable = match.GetZoneId(first, TestZone.Table);
        var secondTable = match.GetZoneId(second, TestZone.Table);
        var discard = match.GetZoneId(second, TestZone.Discard);

        _ = match.PlayNext();

        // Act
        var battle = match.PlayNext();

        // Assert
        var openingCard = scenario.HandA[0].Id;
        var closingCard = scenario.HandB[0].Id;
        battle.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(second)),
            new CardPlayedEvent(match.Id, second, closingCard, secondTable),
            new BattleResolvedEvent(match.Id, openingCard, closingCard, second, first, discard, 0),
            new TurnEndedEvent(match.Id, second),
            new TurnStartedEvent(match.Id, first));

        AssertCards(match.GetCards(second, TestZone.Discard), second, [openingCard, closingCard]);
        match.GetCards(first, TestZone.Table).Should().BeEmpty();
        match.GetCards(second, TestZone.Table).Should().BeEmpty();

        // Act
        var next = match.PlayNext();

        // Assert
        next.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(match.Id, first, scenario.HandA[1].Id, firstTable));
    }

    [Theory(DisplayName = "Repeated disputes return the turn and replay preserves the bank order.")]
    [Trait("Category", "Integration")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CanResolveAndReplayRepeatedDisputesAsync(bool includeDisputeEvents)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerWinsAfterTwoDisputes;
        var first = TestMatch.PlayerA;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var firstTable = match.GetZoneId(first, TestZone.Table);
        var secondTable = match.GetZoneId(second, TestZone.Table);

        var replica = await match.StartReplayAsync(token);

        // Act
        const int DISPUTES = 2;
        for (var pair = 0; pair < DISPUTES; pair++)
        {
            var opening = match.PlayNext();
            replica.Apply(new BatchesCollection([opening]));

            opening.Events.Should().Equal(
                new PlayCardEvent(match.Id, match.GetActorId(first)),
                new CardPlayedEvent(match.Id, first, scenario.HandA[pair].Id, firstTable, pair),
                new TurnEndedEvent(match.Id, first),
                new TurnStartedEvent(match.Id, second));
            replica.State.TurnAutomat.ActivePlayer.Should().Be(second);

            var dispute = match.PlayNext();
            replica.Apply(new BatchesCollection(
                [includeDisputeEvents ? dispute : CreateLegacyBatch(dispute)]));

            dispute.Events.Should().Equal(
                new PlayCardEvent(match.Id, match.GetActorId(second)),
                new CardPlayedEvent(match.Id, second, scenario.HandB[pair].Id, secondTable, pair),
                new BattleDisputedEvent(match.Id, scenario.HandA[pair].Id, scenario.HandB[pair].Id),
                new TurnEndedEvent(match.Id, second),
                new TurnStartedEvent(match.Id, first));

            var cardsA = scenario.HandA.Take(pair + 1).Select(card => card.Id);
            var cardsB = scenario.HandB.Take(pair + 1).Select(card => card.Id);
            AssertCards(match.GetCards(first, TestZone.Table), first, cardsA);
            AssertCards(match.GetCards(second, TestZone.Table), second, cardsB);
            AssertCards(match.GetCards(first, TestZone.Table, replica.State), first, cardsA);
            AssertCards(match.GetCards(second, TestZone.Table, replica.State), second, cardsB);
            match.State.TurnAutomat.ActivePlayer.Should().Be(first);
            replica.State.TurnAutomat.ActivePlayer.Should().Be(first);
        }

        var commandsAfterDisputes = scenario.ExpectedCommands - DISPUTES * 2;
        var finish = match.RunUntilFinished(commandsAfterDisputes);
        foreach (var batch in finish)
        {
            replica.Apply(new BatchesCollection([batch]));
        }

        // Assert
        finish.Should().HaveCount(commandsAfterDisputes);
        var finalOpening = finish[0];
        var finalClosing = finish[1];

        finalOpening.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(first)),
            new CardPlayedEvent(match.Id, first, scenario.HandA[2].Id, firstTable, 2),
            new TurnEndedEvent(match.Id, first),
            new TurnStartedEvent(match.Id, second));
        finalClosing.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(match.Id, second, scenario.HandB[2].Id, secondTable, 2));
        finalClosing.OfType<TurnStartedEvent>().Should().BeEmpty();

        AssertOutcome(match, scenario, finalClosing);
        AssertZones(match, scenario.ExpectedZones, replica.State);

        var expectedBank = scenario.ExpectedZones.Single(zone => zone.Zone is TestZone.Discard).Cards;
        replica.State.Entities.Query<Card>().Select(card => card.Id).Should().BeEquivalentTo(expectedBank);

        replica.State.TurnAutomat.ActivePlayer.Should().Be(second);
        replica.State.Status.Should().Be(MatchStatus.Finished);
        replica.Version.Should().Be(match.Version);
    }

    [Theory(DisplayName = "A refill after a dispute restores the discard in order and the match continues in replay.")]
    [Trait("Category", "Integration")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CanRefillAndReplayDisputeAsync(bool includeDisputeEvents)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerRefillsDuringDispute;
        var checkpoint = scenario.RefillCheckpoint!;
        var first = TestMatch.PlayerA;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var secondHand = match.GetZoneId(second, TestZone.Hand);
        var secondTable = match.GetZoneId(second, TestZone.Table);

        var replica = await match.StartReplayAsync(token);

        var firstPlay = match.PlayNext();
        replica.Apply(new BatchesCollection([firstPlay]));

        var firstBattle = match.PlayNext();
        replica.Apply(new BatchesCollection([firstBattle]));

        var queen = scenario.HandA[0].Id;
        var ace = scenario.HandB[0].Id;
        AssertCards(match.GetCards(second, TestZone.Discard), second, [queen, ace]);
        match.GetCards(second, TestZone.Hand).Should().ContainSingle();

        // Act
        var opening = match.PlayNext();
        replica.Apply(new BatchesCollection([opening]));

        var dispute = match.PlayNext();
        replica.Apply(new BatchesCollection(
            [includeDisputeEvents ? dispute : CreateLegacyBatch(dispute)]));

        // Assert
        firstPlay.OfType<HandRefilledEvent>().Should().BeEmpty();
        firstBattle.OfType<HandRefilledEvent>().Should().BeEmpty();
        opening.OfType<HandRefilledEvent>().Should().BeEmpty();
        dispute.Events.Select(@event => @event.GetType()).Should().Equal(
            typeof(PlayCardEvent),
            typeof(CardPlayedEvent),
            typeof(BattleDisputedEvent),
            typeof(TurnEndedEvent),
            typeof(HandRefilledEvent),
            typeof(TurnStartedEvent));
        dispute.OfType<BattleDisputedEvent>().Should().ContainSingle()
            .Which.Should().Be(new BattleDisputedEvent(match.Id, scenario.HandA[1].Id, scenario.HandB[1].Id));
        dispute.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(match.Id, first));

        var refill = dispute.OfType<HandRefilledEvent>().Should().ContainSingle().Which;
        refill.MatchId.Should().Be(match.Id);
        refill.HandId.Should().Be(secondHand);
        refill.CardIds.Should().Equal(queen, ace);

        match.CommandsPlayed.Should().Be(checkpoint.Commands);
        AssertZones(match, checkpoint.ExpectedZones);
        AssertZones(match, checkpoint.ExpectedZones, replica.State);
        match.State.Status.Should().Be(MatchStatus.Running);
        replica.State.Status.Should().Be(MatchStatus.Running);
        match.State.TurnAutomat.ActivePlayer.Should().Be(first);
        replica.State.TurnAutomat.ActivePlayer.Should().Be(first);

        // Act
        var commandsAfterRefill = scenario.ExpectedCommands - checkpoint.Commands;
        var finish = match.RunUntilFinished(commandsAfterRefill);
        foreach (var batch in finish)
        {
            replica.Apply(new BatchesCollection([batch]));
        }

        // Assert
        finish.Should().HaveCount(commandsAfterRefill);
        var next = finish[0];
        var win = finish[1];

        next.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(
                new CardPlayedEvent(
                    match.Id,
                    first,
                    scenario.HandA[2].Id,
                    match.GetZoneId(first, TestZone.Table),
                    1));
        win.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(match.Id, second, queen, secondTable, 1));

        AssertOutcome(match, scenario, win);
        AssertZones(match, scenario.ExpectedZones, replica.State);
        replica.State.Status.Should().Be(MatchStatus.Finished);
        replica.Version.Should().Be(match.Version);
    }

    [Fact(DisplayName = "When the opponent runs out in the second dispute, the player with cards takes the bank.")]
    [Trait("Category", "Integration")]
    public async Task CanWinDisputeWhenOpponentRunsOutAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.FirstPlayerWinsWhenOpponentRunsOut;
        var first = TestMatch.PlayerA;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var secondTable = match.GetZoneId(second, TestZone.Table);
        var discard = match.GetZoneId(first, TestZone.Discard);

        // Act
        var batches = match.RunUntilFinished(scenario.ExpectedCommands);

        // Assert
        batches.Should().HaveCount(scenario.ExpectedCommands);
        var win = batches[^1];
        var openingCard = scenario.HandA[1].Id;
        var closingCard = scenario.HandB[1].Id;

        win.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(second)),
            new CardPlayedEvent(match.Id, second, closingCard, secondTable, 1),
            new BattleDisputedEvent(match.Id, openingCard, closingCard),
            new BattleResolvedEvent(match.Id, openingCard, closingCard, first, second, discard, 0),
            new MatchWonEvent(match.Id, first));

        AssertOutcome(match, scenario, win);
        match.State.Entities.Query<Card>().Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == first);
    }

    [Fact(DisplayName = "A dispute with no cards left ends in a draw and replay leaves both cards on the table.")]
    [Trait("Category", "Integration")]
    public async Task CanReplayDrawWhenBothPlayersRunOutAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.BothPlayersRunOutInDispute;
        var second = TestMatch.PlayerB;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var replica = await match.StartReplayAsync(token);

        // Act
        var batches = match.RunUntilFinished(scenario.ExpectedCommands);

        // Assert
        AssertCards(
            match.GetCards(TestMatch.PlayerA, TestZone.Hand, replica.State),
            TestMatch.PlayerA,
            [scenario.HandA[0].Id]);

        AssertCards(
            match.GetCards(second, TestZone.Hand, replica.State),
            second,
            [scenario.HandB[0].Id]);

        // Act
        foreach (var batch in batches)
        {
            replica.Apply(new BatchesCollection([batch]));
        }

        // Assert
        batches.Should().HaveCount(scenario.ExpectedCommands);
        var draw = batches[^1];
        var openingCard = scenario.HandA[0].Id;
        var closingCard = scenario.HandB[0].Id;

        draw.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(second)),
            new CardPlayedEvent(match.Id, second, closingCard, match.GetZoneId(second, TestZone.Table)),
            new BattleDisputedEvent(match.Id, openingCard, closingCard),
            new MatchDrawnEvent(match.Id));

        AssertOutcome(match, scenario, draw);
        AssertZones(match, scenario.ExpectedZones, replica.State);
        replica.State.Status.Should().Be(MatchStatus.Finished);
        replica.Version.Should().Be(match.Version);
    }

    [Theory(DisplayName = "The ace wins a two-card match with either starting player.")]
    [Trait("Category", "Integration")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CanWinFinalBattleAsync(bool secondPlayerStarts)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = secondPlayerStarts
            ? TestDataGenerator.SecondPlayerWinsWhenStarting
            : TestDataGenerator.SecondPlayerWinsInOneRound;
        var limit = secondPlayerStarts ? scenario.ExpectedCommands + 1 : scenario.ExpectedCommands;
        var (first, second, openingCard, closingCard) = scenario.FirstPlayer is TestPlayer.A
            ? (TestMatch.PlayerA, TestMatch.PlayerB, scenario.HandA[0].Id, scenario.HandB[0].Id)
            : (TestMatch.PlayerB, TestMatch.PlayerA, scenario.HandB[0].Id, scenario.HandA[0].Id);

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        var firstTable = match.GetZoneId(first, TestZone.Table);
        var secondTable = match.GetZoneId(second, TestZone.Table);
        var discard = match.GetZoneId(TestMatch.PlayerB, TestZone.Discard);

        // Act
        var batches = match.RunUntilFinished(limit);

        // Assert
        batches.Should().HaveCount(scenario.ExpectedCommands);
        var opening = batches[0];
        var win = batches[1];

        match.Startup.OfType<TurnStartedEvent>().Should().ContainSingle()
            .Which.Should().Be(new TurnStartedEvent(match.Id, first));
        opening.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(first)),
            new CardPlayedEvent(match.Id, first, openingCard, firstTable),
            new TurnEndedEvent(match.Id, first),
            new TurnStartedEvent(match.Id, second));
        win.Events.Should().Equal(
            new PlayCardEvent(match.Id, match.GetActorId(second)),
            new CardPlayedEvent(match.Id, second, closingCard, secondTable),
            new BattleResolvedEvent(match.Id, openingCard, closingCard, TestMatch.PlayerB, TestMatch.PlayerA, discard, 0),
            new MatchWonEvent(match.Id, TestMatch.PlayerB));

        AssertOutcome(match, scenario, win);
        match.State.Entities.Query<Card>()
            .Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == TestMatch.PlayerB);
    }

    [Fact(DisplayName = "An unfinished scenario stops after the allowed commands.")]
    [Trait("Category", "Integration")]
    public async Task CannotExceedCommandLimitAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerWinsAfterTwoDisputes;
        var limit = 2;

        using var match = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);

        // Act
        var exception = Record.Exception(() => match.RunUntilFinished(limit));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        TestContext.Current.TestOutputHelper?.WriteLine(exception?.ToString() ?? string.Empty);

        match.CommandsPlayed.Should().Be(limit);
        match.State.Status.Should().Be(MatchStatus.Running);
        match.State.TurnAutomat.ActivePlayer.Should().Be(TestMatch.PlayerA);
    }

    [Fact(DisplayName = "Two matches from the same scenario advance independently and finish with the same bank.")]
    [Trait("Category", "Integration")]
    public async Task CanRunIndependentMatchesFromOneScenarioAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var scenario = TestDataGenerator.SecondPlayerWinsAfterTwoDisputes;

        using var first = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);
        using var second = await TestMatch.Builder.WithScenario(scenario).BuildAsync(token);

        // Act
        var firstRun = first.RunUntilFinished(scenario.ExpectedCommands);

        // Assert
        first.Id.Should().NotBe(second.Id);
        second.Version.Should().Be(second.Startup.MatchVersion);
        second.State.Status.Should().Be(MatchStatus.Running);
        second.State.TurnAutomat.ActivePlayer.Should().Be(TestMatch.PlayerA);
        AssertCards(
            second.GetCards(TestMatch.PlayerA, TestZone.Hand),
            TestMatch.PlayerA,
            scenario.HandA.Select(card => card.Id));
        AssertCards(
            second.GetCards(TestMatch.PlayerB, TestZone.Hand),
            TestMatch.PlayerB,
            scenario.HandB.Select(card => card.Id));
        second.GetCards(TestMatch.PlayerB, TestZone.Discard).Should().BeEmpty();

        // Act
        var secondRun = second.RunUntilFinished(scenario.ExpectedCommands);

        // Assert
        firstRun.Should().HaveCount(scenario.ExpectedCommands);
        secondRun.Should().HaveCount(scenario.ExpectedCommands);
        AssertOutcome(first, scenario, firstRun[^1]);
        AssertOutcome(second, scenario, secondRun[^1]);
    }

    private static void AssertOutcome(TestMatch match, TestScenario scenario, IMatchEventsBatch finalBatch)
    {
        match.CommandsPlayed.Should().Be(scenario.ExpectedCommands);
        match.State.Status.Should().Be(MatchStatus.Finished);

        if (scenario.ExpectedOutcome is TestOutcome.Won)
        {
            var winner = TestMatch.PlayerIdFor(scenario.ExpectedWinner!.Value);
            finalBatch.OfType<MatchWonEvent>().Should().ContainSingle()
                .Which.Should().Be(new MatchWonEvent(match.Id, winner));
            finalBatch.OfType<MatchDrawnEvent>().Should().BeEmpty();
        }
        else
        {
            finalBatch.OfType<MatchDrawnEvent>().Should().ContainSingle().Which.Should().Be(new MatchDrawnEvent(match.Id));
            finalBatch.OfType<MatchWonEvent>().Should().BeEmpty();
        }

        AssertZones(match, scenario.ExpectedZones);
    }

    private static void AssertZones(
        TestMatch match,
        IEnumerable<ExpectedZone> zones,
        IReadOnlyMatchState? state = null)
    {
        foreach (var zone in zones)
        {
            var owner = TestMatch.PlayerIdFor(zone.Player);
            AssertCards(match.GetCards(owner, zone.Zone, state), owner, zone.Cards, zone.FirstPosition);
        }
    }

    private static void AssertCards(
        IEnumerable<Card> cards,
        EntityId owner,
        IEnumerable<EntityId> expected,
        int firstPosition = 0)
    {
        var actual = cards.Select(
            card => (
                card.Id,
                card.Get<PositionComponent>().Position,
                card.Get<OwnerComponent>().CurrentOwnerId));

        actual.Should().Equal(expected.Select((card, index) => (card, firstPosition + index, owner)));
    }

    private static IMatchEventsBatch CreateLegacyBatch(IMatchEventsBatch batch)
    {
        var events = batch.Events
            .Where(@event => @event is not BattleDisputedEvent)
            .ToArray();

        return new LegacyBatch(batch.MatchVersion, events);
    }

    private sealed record LegacyBatch(
        MatchVersion MatchVersion,
        IReadOnlyList<IMatchEvent> Events) : IMatchEventsBatch
    {
        public IEnumerator<IMatchEvent> GetEnumerator() => Events.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
