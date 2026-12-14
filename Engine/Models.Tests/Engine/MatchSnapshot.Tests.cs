using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine;

public sealed class MatchSnapshotTests
{
    [Fact(DisplayName = "Can capture match metadata, turn order, and entity state.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(4);
        var version = new MatchVersion(7);
        var lastEntityId = new EntityId(12);

        var player = new Player(new(1));
        var card = new Card(new(2), [new OwnerComponent(player.Id)]);
        var turns = new TurnOrder([player.Id, new(3)], [new(3)]);

        // Act
        var snapshot = new MatchSnapshot(
            matchId,
            typeId,
            MatchStatus.Running,
            version,
            lastEntityId,
            turns,
            [player, card]);

        // Assert
        snapshot.Should().BeEquivalentTo(new
        {
            MatchId = matchId,
            TypeId = typeId,
            GameStatus = MatchStatus.Running,
            Version = version,
            LastEntityId = lastEntityId,
            Turns = turns
        });
        snapshot.Entities.Should().HaveCount(2);
        snapshot.Entities.Get<Player>(player.Id).Should().NotBeSameAs(player);
        snapshot.Entities.Get<Card>(card.Id).Should().NotBeSameAs(card);
        snapshot.Entities.Get<Card>(card.Id).Get<OwnerComponent>()
            .Should().Be(new OwnerComponent(player.Id));
    }

    [Fact(DisplayName = "Can preserve captured entities when the source changes.")]
    [Trait("Category", "Unit")]
    public void CanCaptureIndependentEntities()
    {
        // Arrange
        var card = new Card(new(1), [new OwnerComponent(new(2))]);
        var entities = new EntitiesCollection([card]);

        // Act
        var snapshot = new MatchSnapshot(
            new(Guid.NewGuid()),
            new(4),
            MatchStatus.Running,
            new(7),
            new(2),
            new TurnOrder([], []),
            entities);

        entities.Get<Card>(card.Id).Set(new OwnerComponent(new(3)));
        entities.Remove(card);

        // Assert
        snapshot.Entities.Should().ContainSingle();
        snapshot.Entities.Get<Card>(card.Id).Get<OwnerComponent>()
            .Should().Be(new OwnerComponent(new(2)));
    }

    [Fact(DisplayName = "Cannot create a match snapshot without a turn order.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutTurnOrder()
    {
        // Act
        var exception = Record.Exception(() => new MatchSnapshot(
            new(Guid.NewGuid()),
            new(4),
            MatchStatus.Created,
            MatchVersion.Default,
            EntityId.Default,
            null!,
            []));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a match snapshot without an entity collection.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEntities()
    {
        // Act
        var exception = Record.Exception(() => new MatchSnapshot(
            new(Guid.NewGuid()),
            new(4),
            MatchStatus.Created,
            MatchVersion.Default,
            EntityId.Default,
            new TurnOrder([], []),
            null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects duplicate entities of the same type and identifier.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithDuplicateEntities()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var id = new EntityId(2);
        var turns = new TurnOrder([], []);
        EntityBase[] entities = [new Card(id), new Card(id)];

        // Act
        var exception = Record.Exception(() => new MatchSnapshot(
            matchId,
            new(4),
            MatchStatus.Created,
            MatchVersion.Default,
            id,
            turns,
            entities));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Fact(DisplayName = "Can copy snapshot metadata and create independent entities.")]
    [Trait("Category", "Unit")]
    public void CanCopySnapshot()
    {
        // Arrange
        var card = new Card(new(5), [new OwnerComponent(new(2))]);
        IMatchSnapshot source = new MatchSnapshot(
            new(Guid.NewGuid()),
            new(4),
            MatchStatus.Finished,
            new(7),
            new(5),
            new TurnOrder([new(2)], []),
            [card]);
        var sourceCard = source.Entities.Get<Card>(card.Id);

        // Act
        var copy = MatchSnapshot.Copy(source);

        // Assert
        copy.Should().NotBeSameAs(source);
        copy.Should().BeEquivalentTo(source, options => options
            .Excluding(snapshot => snapshot.Entities));

        copy.Entities.Should().ContainSingle();
        var copiedCard = copy.Entities.Get<Card>(card.Id);
        copiedCard.Should().NotBeSameAs(sourceCard);
        copiedCard.Get<OwnerComponent>().Should().Be(new OwnerComponent(new(2)));
        copiedCard.Get<OwnerComponent>().Should().NotBeSameAs(
            sourceCard.Get<OwnerComponent>());
    }

    [Fact(DisplayName = "Cannot copy a null match snapshot.")]
    [Trait("Category", "Unit")]
    public void CanNotCopyNullSnapshot()
    {
        // Act
        var exception = Record.Exception(() => MatchSnapshot.Copy(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
