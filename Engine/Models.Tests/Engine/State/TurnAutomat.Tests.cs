using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.State;

public sealed class TurnAutomatTests
{
    [Fact(DisplayName = "Can be created with an empty non-cyclic turn queue.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var automat = new TurnAutomat();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        automat.IsCycled.Should().BeFalse();
        queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Cannot read an active player from an empty turn queue.")]
    [Trait("Category", "Unit")]
    public void CanNotReadActivePlayerFromEmptyQueue()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() =>
            _ = automat.ActivePlayer);

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Can capture an empty turn order with initialized arrays.")]
    [Trait("Category", "Unit")]
    public void CanCaptureEmptyOrder()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var order = automat.Capture();

        // Assert
        order.Cycle.IsDefault.Should().BeFalse();
        order.Cycle.Should().BeEmpty();
        order.Queue.IsDefault.Should().BeFalse();
        order.Queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Can capture the cycle and the remaining turns independently.")]
    [Trait("Category", "Unit")]
    public void CanCaptureTurnOrder()
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);
        var extra = new EntityId(3);

        var automat = new TurnAutomat();
        automat.SetCycle([first, second]);
        automat.MoveNext();
        automat.SetNext(extra, extra);

        // Act
        var order = automat.Capture();

        automat.DropCycle();
        automat.MoveNext();

        // Assert
        order.Cycle.Should().Equal(first, second);
        order.Queue.Should().Equal(second, extra, extra);
    }

    [Fact(DisplayName = "Can restore queued turns and resume the saved cycle.")]
    [Trait("Category", "Unit")]
    public void CanRestoreCyclicOrder()
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);
        var extra = new EntityId(3);
        var order = new TurnOrder([first, second], [second, extra]);

        var automat = new TurnAutomat();
        automat.SetCycle([new(9)]);

        // Act
        automat.Restore(order);
        var activePlayer = automat.ActivePlayer;
        var restoredQueue = automat.GetEnumerable().ToArray();

        automat.MoveNext();
        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        activePlayer.Should().Be(second);
        restoredQueue.Should().Equal(second, extra);
        automat.IsCycled.Should().BeTrue();
        queue.Should().Equal(first, second);
    }

    [Fact(DisplayName = "Can restore one-time turns over a previously repeating cycle.")]
    [Trait("Category", "Unit")]
    public void CanRestoreNonCyclicOrder()
    {
        // Arrange
        var player = new EntityId(3);
        var order = new TurnOrder([], [player]);

        var automat = new TurnAutomat();
        automat.SetCycle([new(9)]);

        // Act
        automat.Restore(order);
        var activePlayer = automat.ActivePlayer;

        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        activePlayer.Should().Be(player);
        automat.IsCycled.Should().BeFalse();
        queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Can restore an empty turn order over an existing queue.")]
    [Trait("Category", "Unit")]
    public void CanRestoreEmptyOrder()
    {
        // Arrange
        var order = new TurnOrder([], []);

        var automat = new TurnAutomat();
        automat.SetCycle([new(9)]);

        // Act
        automat.Restore(order);
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        automat.IsCycled.Should().BeFalse();
        queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Cannot restore a null turn order.")]
    [Trait("Category", "Unit")]
    public void CanNotRestoreNullOrder()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() => automat.Restore(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can repeat the configured player cycle after its last turn.")]
    [Trait("Category", "Unit")]
    public void CanRepeatCycle()
    {
        // Arrange
        var automat = new TurnAutomat();

        EntityId[] players = [new(1), new(2)];
        automat.SetCycle(players);

        // Act
        automat.MoveNext();
        var secondPlayer = automat.ActivePlayer;
        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        secondPlayer.Should().Be(players[1]);
        automat.IsCycled.Should().BeTrue();
        automat.ActivePlayer.Should().Be(players[0]);
        queue.Should().Equal(players);
    }

    [Fact(DisplayName = "Can replace the player cycle and discard previously queued turns.")]
    [Trait("Category", "Unit")]
    public void CanReplaceCycle()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetCycle([new(1), new(2)]);
        automat.SetNext(new EntityId(3));

        // Act
        automat.SetCycle([new(4), new(5)]);
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        queue.Should().Equal(new EntityId(4), new EntityId(5));
    }

    [Fact(DisplayName = "Can isolate the configured cycle from changes to the input collection.")]
    [Trait("Category", "Unit")]
    public void CanCopyCycleOrder()
    {
        // Arrange
        var automat = new TurnAutomat();

        EntityId[] players = [new(1), new(2)];
        automat.SetCycle(players);

        // Act
        players[0] = new(9);
        automat.MoveNext();
        automat.MoveNext();

        // Assert
        automat.ActivePlayer.Should().Be(new EntityId(1));
    }

    [Fact(DisplayName = "Can reset both the cycle and queue with an empty cycle.")]
    [Trait("Category", "Unit")]
    public void CanSetEmptyCycle()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetCycle([new(1), new(2)]);

        // Act
        automat.SetCycle([]);
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        automat.IsCycled.Should().BeFalse();
        queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Cannot configure a cycle without a player collection.")]
    [Trait("Category", "Unit")]
    public void CanNotSetCycleWithoutPlayers()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() =>
            automat.SetCycle(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can disable cycling while preserving the remaining turns.")]
    [Trait("Category", "Unit")]
    public void CanDropCycle()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetCycle([new(1), new(2)]);

        // Act
        automat.DropCycle();
        var remaining = automat.GetEnumerable().ToArray();
        automat.MoveNext();
        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        remaining.Should().Equal(new EntityId(1), new EntityId(2));
        automat.IsCycled.Should().BeFalse();
        queue.Should().BeEmpty();
    }

    [Fact(DisplayName = "Can insert turns after the active player without replacing it.")]
    [Trait("Category", "Unit")]
    public void CanInsertNextTurns()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetCycle([new(1), new(2)]);

        // Act
        automat.SetNext(new EntityId(3), new EntityId(4));
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        automat.ActivePlayer.Should().Be(new EntityId(1));
        queue.Should().Equal(
            new EntityId(1),
            new EntityId(3),
            new EntityId(4),
            new EntityId(2));
    }

    [Fact(DisplayName = "Can initialize an empty non-cyclic queue with the supplied turns.")]
    [Trait("Category", "Unit")]
    public void CanInitializeQueue()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        automat.SetNext(new EntityId(1), new EntityId(2));
        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        automat.IsCycled.Should().BeFalse();
        automat.ActivePlayer.Should().Be(new EntityId(2));
        queue.Should().Equal(new EntityId(2));
    }

    [Fact(DisplayName = "Cannot insert turns without a player collection.")]
    [Trait("Category", "Unit")]
    public void CanNotSetNextWithoutPlayers()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() =>
            automat.SetNext(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot insert an empty sequence of turns.")]
    [Trait("Category", "Unit")]
    public void CanNotSetNextWithEmptyPlayers()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() =>
            automat.SetNext([]));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Can remove queued turns after a player while preserving the cycle.")]
    [Trait("Category", "Unit")]
    public void CanDropQueueAfterPlayer()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetCycle([new(1), new(2), new(3)]);

        // Act
        automat.DropQueueAfter(new(2));
        var remaining = automat.GetEnumerable().ToArray();
        automat.MoveNext();
        automat.MoveNext();
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        remaining.Should().Equal(new EntityId(1), new EntityId(2));
        queue.Should().Equal(new EntityId(1), new EntityId(2), new EntityId(3));
    }

    [Fact(DisplayName = "Can truncate the queue after the first turn of a player.")]
    [Trait("Category", "Unit")]
    public void CanDropQueueAfterFirstPlayerTurn()
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);
        var third = new EntityId(3);

        var automat = new TurnAutomat();
        automat.SetNext(first, second, third, second);

        // Act
        automat.DropQueueAfter(second);
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        queue.Should().Equal(first, second);
    }

    [Fact(DisplayName = "Cannot truncate the turn queue after an absent player.")]
    [Trait("Category", "Unit")]
    public void CanNotDropQueueAfterAbsentPlayer()
    {
        // Arrange
        var automat = new TurnAutomat();
        automat.SetNext(new EntityId(1));

        // Act
        var exception = Record.Exception(() =>
            automat.DropQueueAfter(new(2)));
        var queue = automat.GetEnumerable().ToArray();

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        queue.Should().Equal(new EntityId(1));
    }

    [Fact(DisplayName = "Cannot advance an empty turn queue.")]
    [Trait("Category", "Unit")]
    public void CanNotAdvanceEmptyQueue()
    {
        // Arrange
        var automat = new TurnAutomat();

        // Act
        var exception = Record.Exception(() =>
            automat.MoveNext());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
