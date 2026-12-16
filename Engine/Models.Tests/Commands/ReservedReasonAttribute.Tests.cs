using System.Reflection;

using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Commands;

public sealed class ReservedReasonAttributeTests
{
    [Fact(DisplayName = "Stores a single reservation as equal inclusive bounds.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var attribute = new ReservedReasonAttribute(1000);

        // Assert
        attribute.First.Should().Be(1000);
        attribute.Last.Should().Be(1000);
    }

    [Fact(DisplayName = "Stores both inclusive reservation bounds.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithRange()
    {
        // Act
        var attribute = new ReservedReasonAttribute(1000, 2000);

        // Assert
        attribute.First.Should().Be(1000);
        attribute.Last.Should().Be(2000);
    }

    [Fact(DisplayName = "Reflection returns all inherited reason reservations.")]
    [Trait("Category", "Unit")]
    public void CanReadInheritedReservations()
    {
        // Act
        var reservations = typeof(ChildReason)
            .GetCustomAttributes<ReservedReasonAttribute>(inherit: true)
            .Select(attribute => (attribute.First, attribute.Last))
            .ToArray();

        // Assert
        reservations.Should().BeEquivalentTo([(1000, 1000), (1010, 1020)]);
    }

    [ReservedReason(1000)]
    [ReservedReason(1010, 1020)]
    private abstract class ParentReason : CommandReason;

    private abstract class ChildReason : ParentReason;
}
