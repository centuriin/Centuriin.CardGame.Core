using Centuriin.CardGame.Core.Application.Logic.Context.Replica;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Events;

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
    [Fact(DisplayName = "Accepts a remote context service.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var accessor = new ReplicaAccessor(Mock.Of<IRemoteService>(MockBehavior.Strict));

        // Assert
        accessor.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a remote context service.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutRemoteService()
    {
        // Act
        var exception = Record.Exception(() => new ReplicaAccessor(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Forwards the original restoration request and token.")]
    [Trait("Category", "Unit")]
    public async Task ForwardsRestorationRequestAsync()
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
}
