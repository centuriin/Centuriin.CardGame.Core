using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.ECS.Factories;

public sealed class CardFactoryTests
{
    [Fact(DisplayName = "Cannot create a card factory without an identifier provider.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEntityIdProvider()
    {
        // Act
        var exception = Record.Exception(() => new CardFactory(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Creates card entities in template and allocation order.")]
    [Trait("Category", "Unit")]
    public void CanCreateEntitiesFromTemplates()
    {
        // Arrange
        var firstOwner = new OwnerComponent(new(7));
        var secondOwner = new OwnerComponent(new(8));

        var firstTemplate = new CardTemplate(new(11), [firstOwner]);
        var secondTemplate = new CardTemplate(new(12), [secondOwner]);

        EntityId[] ids = [new(43), new(44)];

        var provider = new Mock<IEntityIdProvider>(MockBehavior.Strict);
        provider.SetupSequence(x => x.GetNextId())
            .Returns(ids[0])
            .Returns(ids[1]);

        var factory = new CardFactory(provider.Object);

        // Act
        var entities = factory.Create(firstTemplate, secondTemplate);
        var entityIds = entities.Select(entity => entity.Id).ToArray();

        // Assert
        provider.Invocations.Should().HaveCount(2);
        entityIds.Should().Equal(ids);
        entities[0].Get<OwnerComponent>().Should().Be(firstOwner);
        entities[1].Get<OwnerComponent>().Should().Be(secondOwner);
        entities[0].Get<TemplateComponent>().TemplateId.Should().Be(firstTemplate.Id);
        entities[1].Get<TemplateComponent>().TemplateId.Should().Be(secondTemplate.Id);
    }

    [Fact(DisplayName = "Can edit one created entity without modifying another entity or its template.")]
    [Trait("Category", "Unit")]
    public void CanEditCreatedEntitiesIndependently()
    {
        // Arrange
        var owner = new OwnerComponent(new(7));

        CardTemplate template = new(new(11), [owner]);

        EntityId[] ids = [new(1), new(2)];

        var allocationCalls = 0;
        var provider = new Mock<IEntityIdProvider>(MockBehavior.Strict);
        provider.Setup(x => x.GetNextId())
            .Returns(() => ids[allocationCalls++]);

        var factory = new CardFactory(provider.Object);

        var entities = factory.Create(template, template);

        // Act
        entities[0].Set(new OwnerComponent(new(8)));

        // Assert
        allocationCalls.Should().Be(2);
        entities[0].Get<OwnerComponent>().CurrentOwnerId.Should().Be(new EntityId(8));
        entities[1].Get<OwnerComponent>().Should().BeSameAs(owner);
        template.Components.Should().Equal(owner);
    }

    [Fact(DisplayName = "Can create an empty batch without allocating entity identifiers.")]
    [Trait("Category", "Unit")]
    public void CanCreateEmptyBatch()
    {
        // Arrange
        var factory = new CardFactory(Mock.Of<IEntityIdProvider>(MockBehavior.Strict));

        // Act
        var entities = factory.Create([]);

        // Assert
        entities.Should().BeEmpty();
    }

    [Fact(DisplayName = "Rejects a null template collection before allocating cards.")]
    [Trait("Category", "Unit")]
    public void CanNotCreateFromNullTemplates()
    {
        // Arrange
        var factory = new CardFactory(Mock.Of<IEntityIdProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => factory.Create(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
