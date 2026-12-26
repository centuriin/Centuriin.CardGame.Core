using Centuriin.CardGame.Core.Application.Logic.Context.Replica;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ReplicaAccessor =
    ReplicaContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;
using IRemoteService =
    IRemoteMatchContextService<MatchRestorationContextRequest, MatchRestorationContext>;

public sealed class ReplicaContextAccessorTests
{
    [Fact(DisplayName = "Can be created with a remote context service.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var accessor = new ReplicaAccessor(Mock.Of<IRemoteService>(MockBehavior.Strict));

        // Assert
        accessor.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a remote context service.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutRemoteService()
    {
        // Act
        var exception = Record.Exception(() => new ReplicaAccessor(null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can forward the original restoration request and token.")]
    [Trait("Category", "Unit")]
    public async Task CanForwardRestorationRequestAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var request = new MatchRestorationContextRequest(new(Guid.NewGuid()), new(100));
        var response = new MatchRestorationContext(
            request.MatchId,
            new BatchesCollection(
                [
                    new TestBatch(new(101)),
                    new TestBatch(new(102)),
                    new TestBatch(new(103))
                ]));

        var calls = 0;
        var remote = new Mock<IRemoteService>(MockBehavior.Strict);
        remote.Setup(x => x.GetContextAsync(request, token))
            .Callback(() => calls++)
            .ReturnsAsync(response);

        var accessor = new ReplicaAccessor(remote.Object);

        // Act
        var context = await accessor.GetContextAsync(request, token);

        // Assert
        calls.Should().Be(1);
        context.Should().BeSameAs(response);
    }

    [Fact(DisplayName = "Can forward the original loading request and token.")]
    [Trait("Category", "Unit")]
    public async Task CanForwardLoadingRequestAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var request = new MatchLoadingContextRequest(new(Guid.NewGuid()));
        var response = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(request.MatchId, MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));

        var calls = 0;
        var remote = new Mock<IRemoteMatchContextService<MatchLoadingContextRequest, MatchLoadingContext>>(
            MockBehavior.Strict);
        remote.Setup(x => x.GetContextAsync(request, token))
            .Callback(() => calls++)
            .ReturnsAsync(response);

        var accessor = new ReplicaContextAccessor<MatchLoadingContextRequest, MatchLoadingContext>(remote.Object);

        // Act
        var context = await accessor.GetContextAsync(request, token);

        // Assert
        calls.Should().Be(1);
        context.Should().BeSameAs(response);
    }
}
