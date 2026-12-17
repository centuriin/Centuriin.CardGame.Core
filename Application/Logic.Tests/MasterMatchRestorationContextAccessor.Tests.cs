using Centuriin.CardGame.Core.Application.Logic.Context.Master;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MasterMatchRestorationContextAccessorTests
{
    [Fact(DisplayName = "Accepts a match events repository.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var accessor = new MasterMatchRestorationContextAccessor(
            Mock.Of<IMatchEventsRepository>(MockBehavior.Strict));

        // Assert
        accessor.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a match events repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEventsRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchRestorationContextAccessor(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Reads after the request version and returns the same batches.")]
    [Trait("Category", "Unit")]
    public async Task ReadsAfterRequestedVersionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var request = new MatchRestorationContextRequest(new(Guid.NewGuid()), new(100));
        var batches = new BatchesCollection(
            [new TestBatch(new(101)), new TestBatch(new(102))]);

        var calls = 0;
        var repository = new Mock<IMatchEventsRepository>(MockBehavior.Strict);
        repository.Setup(x => x.ReadAfterAsync(
                request.MatchId,
                request.AfterVersion,
                token))
            .Callback(() => calls++)
            .ReturnsAsync(batches);

        var accessor = new MasterMatchRestorationContextAccessor(repository.Object);

        // Act
        var context = await accessor.GetContextAsync(request, token);

        // Assert
        calls.Should().Be(1);
        context.MatchId.Should().Be(request.MatchId);
        context.Batches.Should().BeSameAs(batches);
    }

    [Fact(DisplayName = "Requires a restoration request before reading the repository.")]
    [Trait("Category", "Unit")]
    public async Task CanNotReadWithoutRequestAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var accessor = new MasterMatchRestorationContextAccessor(
            Mock.Of<IMatchEventsRepository>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            accessor.GetContextAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
