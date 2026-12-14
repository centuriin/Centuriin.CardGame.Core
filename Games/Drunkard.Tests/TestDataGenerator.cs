using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public static class TestDataGenerator
{
    public static TestScenario SecondPlayerWinsInOneRound { get; } = new(
        nameof(SecondPlayerWinsInOneRound),
        TestPlayer.A,
        [new(new(11), CardRank.Six)],
        [new(new(12), CardRank.Ace)],
        2,
        TestOutcome.Won,
        TestPlayer.B,
        [
            new(TestPlayer.B, TestZone.Discard, [new(11), new(12)]),
            new(TestPlayer.A, TestZone.Table, []),
            new(TestPlayer.B, TestZone.Table, [])
        ]);

    public static TestScenario SecondPlayerWinsWhenStarting { get; } = new(
        nameof(SecondPlayerWinsWhenStarting),
        TestPlayer.B,
        [new(new(11), CardRank.Six)],
        [new(new(12), CardRank.Ace)],
        2,
        TestOutcome.Won,
        TestPlayer.B,
        [
            new(TestPlayer.B, TestZone.Discard, [new(12), new(11)]),
            new(TestPlayer.A, TestZone.Table, []),
            new(TestPlayer.B, TestZone.Table, [])
        ]);

    public static TestScenario BothPlayersRunOutInDispute { get; } = new(
        nameof(BothPlayersRunOutInDispute),
        TestPlayer.A,
        [new(new(11), CardRank.Seven)],
        [new(new(12), CardRank.Seven)],
        2,
        TestOutcome.Drawn,
        null,
        [
            new(TestPlayer.A, TestZone.Table, [new(11)]),
            new(TestPlayer.B, TestZone.Table, [new(12)])
        ]);

    public static TestScenario SecondPlayerWinsAfterTwoDisputes { get; } = new(
        nameof(SecondPlayerWinsAfterTwoDisputes),
        TestPlayer.A,
        [new(new(11), CardRank.Seven), new(new(13), CardRank.Nine), new(new(15), CardRank.Queen)],
        [new(new(12), CardRank.Seven), new(new(14), CardRank.Nine), new(new(16), CardRank.King)],
        6,
        TestOutcome.Won,
        TestPlayer.B,
        [
            new(TestPlayer.B, TestZone.Discard, [new(11), new(12), new(13), new(14), new(15), new(16)]),
            new(TestPlayer.A, TestZone.Table, []),
            new(TestPlayer.B, TestZone.Table, [])
        ]);

    public static TestScenario SecondPlayerRefillsDuringDispute { get; } = new(
        nameof(SecondPlayerRefillsDuringDispute),
        TestPlayer.A,
        [new(new(11), CardRank.Queen), new(new(13), CardRank.Seven), new(new(15), CardRank.Nine)],
        [new(new(12), CardRank.Ace), new(new(14), CardRank.Seven)],
        6,
        TestOutcome.Won,
        TestPlayer.B,
        [
            new(TestPlayer.B, TestZone.Hand, [new(12)], FirstPosition: 1),
            new(TestPlayer.B, TestZone.Discard, [new(13), new(14), new(15), new(11)]),
            new(TestPlayer.A, TestZone.Table, []),
            new(TestPlayer.B, TestZone.Table, [])
        ],
        new(
            4,
            [
                new(TestPlayer.B, TestZone.Hand, [new(11), new(12)]),
                new(TestPlayer.B, TestZone.Discard, [])
            ]));

    public static TestScenario FirstPlayerWinsWhenOpponentRunsOut { get; } = new(
        nameof(FirstPlayerWinsWhenOpponentRunsOut),
        TestPlayer.A,
        [new(new(11), CardRank.Seven), new(new(13), CardRank.Nine), new(new(15), CardRank.Queen)],
        [new(new(12), CardRank.Seven), new(new(14), CardRank.Nine)],
        4,
        TestOutcome.Won,
        TestPlayer.A,
        [
            new(TestPlayer.A, TestZone.Hand, [new(15)], FirstPosition: 2),
            new(TestPlayer.A, TestZone.Discard, [new(11), new(12), new(13), new(14)]),
            new(TestPlayer.A, TestZone.Table, []),
            new(TestPlayer.B, TestZone.Table, [])
        ]);
}

public sealed record TestScenario(
    string Name,
    TestPlayer FirstPlayer,
    ImmutableArray<TestCard> HandA,
    ImmutableArray<TestCard> HandB,
    int ExpectedCommands,
    TestOutcome ExpectedOutcome,
    TestPlayer? ExpectedWinner,
    ImmutableArray<ExpectedZone> ExpectedZones,
    TestCheckpoint? RefillCheckpoint = null);

public sealed record TestCard(EntityId Id, CardRank Rank);

public sealed record ExpectedZone(
    TestPlayer Player,
    TestZone Zone,
    ImmutableArray<EntityId> Cards,
    int FirstPosition = 0);

public sealed record TestCheckpoint(int Commands, ImmutableArray<ExpectedZone> ExpectedZones);

public enum TestPlayer
{
    A,
    B
}

public enum TestZone
{
    Hand,
    Table,
    Discard
}

public enum TestOutcome
{
    Won,
    Drawn
}
