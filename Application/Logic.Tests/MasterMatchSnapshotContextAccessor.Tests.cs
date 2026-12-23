using Centuriin.CardGame.Core.Application.Logic.Context.Master;
using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ILogger = ICoreLogger<MasterMatchSnapshotContextAccessor>;

public sealed class MasterMatchSnapshotContextAccessorTests
{
    [Fact(DisplayName = "Accepts the repositories, initializer, and logger.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var accessor = new MasterMatchSnapshotContextAccessor(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict),
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>(MockBehavior.Strict));

        // Assert
        accessor.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a matches repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutMatchesRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchSnapshotContextAccessor(
                null!,
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a match description repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutDescriptionRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchSnapshotContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a snapshots repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSnapshotsRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchSnapshotContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a game initializer.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutGameInitializer()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchSnapshotContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<ILogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a logger.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchSnapshotContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Checks the status before loading a stored snapshot.")]
    [InlineData(null)]
    [InlineData(MatchStatus.Created)]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [Trait("Category", "Unit")]
    public async Task LoadsExistingSnapshotAfterCheckingStatusAsync(MatchStatus? status)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(7),
            new(3),
            new([], []),
            []);
        var calls = new List<string>();

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchesRepository.FindStatusAsync)))
            .ReturnsAsync(status);

        var snapshots = new Mock<IMatchSnapshotsRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSnapshotsRepository.FindAsync)))
            .ReturnsAsync(snapshot);

        var logger = new Mock<ILogger>(MockBehavior.Strict);
        logger.Setup(x => x.LogDebug(It.IsAny<string>()));

        var accessor = new MasterMatchSnapshotContextAccessor(
            matches.Object,
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            snapshots.Object,
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            logger.Object);

        // Act
        var context = await accessor.GetContextAsync(new(matchId), token);

        // Assert
        context.Snapshot.Should().BeSameAs(snapshot);
        calls.Should().Equal(
            nameof(IMatchesRepository.FindStatusAsync),
            nameof(IMatchSnapshotsRepository.FindAsync));
    }

    [Fact(DisplayName = "Creates a snapshot when status and snapshot are missing.")]
    [Trait("Category", "Unit")]
    public async Task CreatesInitialSnapshotWhenStatusIsMissingAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var description = new MatchDescription(
            matchId,
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);
        var lastEntityId = new EntityId(3);
        var calls = new List<string>();
        var savedSnapshots = new List<IMatchSnapshot>();

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchesRepository.FindStatusAsync)))
            .ReturnsAsync((MatchStatus?)null);

        var snapshots = new Mock<IMatchSnapshotsRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSnapshotsRepository.FindAsync)))
            .ReturnsAsync((IMatchSnapshot?)null);
        snapshots.Setup(x => x.AddOrUpdateSnapshotAsync(
                It.Is<IMatchSnapshot>(snapshot => snapshot.MatchId == matchId
                    && snapshot.GameStatus == MatchStatus.Created
                    && snapshot.Version == MatchVersion.Default
                    && snapshot.LastEntityId == lastEntityId),
                token))
            .Callback<IMatchSnapshot, CancellationToken>((snapshot, _) =>
            {
                calls.Add(nameof(IMatchSnapshotsRepository.AddOrUpdateSnapshotAsync));
                savedSnapshots.Add(snapshot);
            })
            .Returns(Task.CompletedTask);

        var descriptions = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        descriptions.Setup(x => x.FindAsync(matchId, token))
            .ReturnsAsync(description);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.GetEnumerator())
            .Returns(() => Enumerable.Empty<EntityBase>().GetEnumerator());

        var initialState = new Mock<IInitialStateContext>(MockBehavior.Strict);
        initialState.SetupGet(x => x.LastEntityId)
            .Returns(lastEntityId);
        initialState.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var initializer = new Mock<IMatchInitializer>(MockBehavior.Strict);
        initializer.Setup(x => x.InitializeAsync(description, token))
            .Callback(() => calls.Add(nameof(IMatchInitializer.InitializeAsync)))
            .ReturnsAsync(initialState.Object);

        var logger = new Mock<ILogger>(MockBehavior.Strict);
        logger.Setup(x => x.LogDebug(It.IsAny<string>()));

        var accessor = new MasterMatchSnapshotContextAccessor(
            matches.Object,
            descriptions.Object,
            snapshots.Object,
            initializer.Object,
            logger.Object);

        // Act
        var context = await accessor.GetContextAsync(new(matchId), token);

        // Assert
        savedSnapshots.Should().ContainSingle().Which.Should().BeSameAs(context.Snapshot);
        calls.Should().Equal(
            nameof(IMatchesRepository.FindStatusAsync),
            nameof(IMatchSnapshotsRepository.FindAsync),
            nameof(IMatchInitializer.InitializeAsync),
            nameof(IMatchSnapshotsRepository.AddOrUpdateSnapshotAsync));
    }

    [Fact(DisplayName = "Rejects an aborted match before accessing snapshots.")]
    [Trait("Category", "Unit")]
    public async Task RejectsAbortedMatchBeforeSnapshotAccessAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .ReturnsAsync(MatchStatus.Aborted);

        var accessor = new MasterMatchSnapshotContextAccessor(
            matches.Object,
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            accessor.GetContextAsync(new(matchId), token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
