using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MasterMatchJournalHandlerTests
{
    [Fact(DisplayName = "Can be created with a match events repository.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new MasterMatchJournalHandler(
            Mock.Of<IMatchEventsRepository>(MockBehavior.Strict));

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a match events repository.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutEventsRepository()
    {
        // Act
        var exception = Record.Exception(() => new MasterMatchJournalHandler(null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can wait for the journal to append the original startup batch once.")]
    [Trait("Category", "Unit")]
    public async Task CanAppendStartupBatchOnceAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(1));
        var write = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var appended = new List<IMatchEventsBatch>();
        var repository = new Mock<IMatchEventsRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AppendAsync(matchId, batch, token))
            .Callback<MatchId, IMatchEventsBatch, CancellationToken>((_, item, _) => appended.Add(item))
            .Returns(write.Task);

        var handler = new MasterMatchJournalHandler(repository.Object);

        // Act
        var handling = handler.HandleAsync(new MatchRunningEvent(matchId, batch), token);
        var completedBeforeWrite = handling.IsCompleted;
        write.SetResult();
        await handling.WaitAsync(TimeSpan.FromSeconds(5), token);

        // Assert
        completedBeforeWrite.Should().BeFalse();
        appended.Should().ContainSingle()
            .Which.Should().BeSameAs(batch);
    }

    [Fact(DisplayName = "Cannot append a startup batch without the running event.")]
    [Trait("Category", "Unit")]
    public async Task CannotAppendWithoutRunningEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MasterMatchJournalHandler(
            Mock.Of<IMatchEventsRepository>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync((MatchRunningEvent)null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can append the original command batch once with the caller's token.")]
    [Trait("Category", "Unit")]
    public async Task CanAppendCommandBatchOnceAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(7));

        var appended = new List<IMatchEventsBatch>();
        var repository = new Mock<IMatchEventsRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AppendAsync(matchId, batch, token))
            .Callback<MatchId, IMatchEventsBatch, CancellationToken>((_, item, _) => appended.Add(item))
            .Returns(Task.CompletedTask);

        var handler = new MasterMatchJournalHandler(repository.Object);

        // Act
        await handler.HandleAsync(new NewMatchEventsBatchCreatedEvent(matchId, batch), token);

        // Assert
        appended.Should().ContainSingle()
            .Which.Should().BeSameAs(batch);
    }

    [Fact(DisplayName = "Cannot append a command batch without the batch creation event.")]
    [Trait("Category", "Unit")]
    public async Task CannotAppendWithoutBatchCreatedEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MasterMatchJournalHandler(
            Mock.Of<IMatchEventsRepository>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync((NewMatchEventsBatchCreatedEvent)null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot confirm a command batch when its append fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotConfirmCommandBatchWhenAppendFailsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(7));
        var failure = new IOException("The append response was lost.");

        var appendCalls = 0;
        var repository = new Mock<IMatchEventsRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AppendAsync(matchId, batch, token))
            .Callback(() => appendCalls++)
            .Returns(Task.FromException(failure));

        var handler = new MasterMatchJournalHandler(repository.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync(new NewMatchEventsBatchCreatedEvent(matchId, batch), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);

        appendCalls.Should().Be(1);
    }
}
