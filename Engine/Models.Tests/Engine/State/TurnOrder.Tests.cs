using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.State;

public sealed class TurnOrderTests
{
    [Fact(DisplayName = "Can retain the repeating cycle and the remaining turns.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);
        var extra = new EntityId(3);
        ImmutableArray<EntityId> cycle = [first, second];
        ImmutableArray<EntityId> queue = [second, extra, extra];

        // Act
        var order = new TurnOrder(cycle, queue);

        // Assert
        order.Cycle.Should().Equal(cycle);
        order.Queue.Should().Equal(queue);
    }
}
