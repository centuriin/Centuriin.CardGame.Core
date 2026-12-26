using Centuriin.CardGame.Core.Application.Logic.Context.Master;
using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ILogger = ICoreLogger<MasterMatchLoadingContextAccessor>;

public sealed class MasterMatchLoadingContextAccessorTests
{
    [Fact(DisplayName = "Can be created with loading dependencies.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var accessor = new MasterMatchLoadingContextAccessor(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict),
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            Mock.Of<IGameModulesCache>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Assert
        accessor.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a matches repository.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutMatchesRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                null!,
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IGameModulesCache>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a description repository.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutDescriptionRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<IGameModulesCache>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a game modules cache.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutModulesCache()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a snapshots repository.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutSnapshotsRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IGameModulesCache>(MockBehavior.Strict),
                null!,
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                Mock.Of<ILogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a match initializer.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutMatchInitializer()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IGameModulesCache>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                null!,
                Mock.Of<ILogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a logger.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchLoadingContextAccessor(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
                Mock.Of<IGameModulesCache>(MockBehavior.Strict),
                Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
                Mock.Of<IMatchInitializer>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can return the profile and stored snapshot for an allowed match.")]
    [InlineData(null)]
    [InlineData(MatchStatus.Created)]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [Trait("Category", "Unit")]
    public async Task CanReturnProfileAndStoredSnapshotAsync(MatchStatus? status)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var description = new MatchDescription(
            matchId,
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);
        var profile = Mock.Of<IGameProfile>(MockBehavior.Strict);
        var snapshot = new MatchSnapshot(matchId, MatchStatus.Running, new(7), new(3), new([], []), []);
        var calls = new List<string>();

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchesRepository.FindStatusAsync)))
            .ReturnsAsync(status);

        var descriptions = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        descriptions.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read description"))
            .ReturnsAsync(description);

        var module = new Mock<IGameModule>(MockBehavior.Strict);
        module.SetupGet(x => x.GameProfile)
            .Callback(() => calls.Add(nameof(IGameModule.GameProfile)))
            .Returns(profile);

        var modules = new Mock<IGameModulesCache>(MockBehavior.Strict);
        modules.Setup(x => x.GetModuleAsync(description.GameTypeId, token))
            .Callback(() => calls.Add(nameof(IGameModulesCache.GetModuleAsync)))
            .ReturnsAsync(module.Object);

        var snapshots = new Mock<IMatchSnapshotsRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read snapshot"))
            .ReturnsAsync(snapshot);

        var accessor = new MasterMatchLoadingContextAccessor(
            matches.Object,
            descriptions.Object,
            modules.Object,
            snapshots.Object,
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Act
        var context = await accessor.GetContextAsync(new(matchId), token);

        // Assert
        context.Profile.Should().BeSameAs(profile);
        context.Snapshot.Should().BeSameAs(snapshot);
        context.MatchId.Should().Be(matchId);
        calls.Should().Equal(
            nameof(IMatchesRepository.FindStatusAsync),
            "read description",
            nameof(IGameModulesCache.GetModuleAsync),
            nameof(IGameModule.GameProfile),
            "read snapshot");
    }

    [Fact(DisplayName = "Can save the initial snapshot before returning and reuse it on the next request.")]
    [Trait("Category", "Unit")]
    public async Task CanSaveAndReuseInitialSnapshotAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var description = new MatchDescription(
            matchId,
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);
        var profile = Mock.Of<IGameProfile>(MockBehavior.Strict);
        var lastEntityId = new EntityId(7);
        var player = new Player(new(3));
        EntityBase[] entities = [player];
        var calls = new List<string>();
        var save = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IMatchSnapshot? stored = null;

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchesRepository.FindStatusAsync)))
            .ReturnsAsync((MatchStatus?)null);

        var descriptions = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        descriptions.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read description"))
            .ReturnsAsync(description);

        var module = new Mock<IGameModule>(MockBehavior.Strict);
        module.SetupGet(x => x.GameProfile)
            .Callback(() => calls.Add(nameof(IGameModule.GameProfile)))
            .Returns(profile);

        var modules = new Mock<IGameModulesCache>(MockBehavior.Strict);
        modules.Setup(x => x.GetModuleAsync(description.GameTypeId, token))
            .Callback(() => calls.Add(nameof(IGameModulesCache.GetModuleAsync)))
            .ReturnsAsync(module.Object);

        var snapshots = new Mock<IMatchSnapshotsRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read snapshot"))
            .ReturnsAsync(() => stored);
        snapshots.Setup(x => x.AddOrUpdateSnapshotAsync(
                It.Is<IMatchSnapshot>(snapshot => snapshot.MatchId == matchId),
                token))
            .Callback<IMatchSnapshot, CancellationToken>((snapshot, _) =>
            {
                calls.Add("save snapshot");
                stored = snapshot;
            })
            .Returns(save.Task);

        var initialEntities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        initialEntities.Setup(x => x.GetEnumerator())
            .Returns(() => ((IEnumerable<EntityBase>)entities).GetEnumerator());

        var initialState = new Mock<IInitialStateContext>(MockBehavior.Strict);
        initialState.SetupGet(x => x.LastEntityId)
            .Returns(lastEntityId);
        initialState.SetupGet(x => x.Entities)
            .Returns(initialEntities.Object);

        var initializer = new Mock<IMatchInitializer>(MockBehavior.Strict);
        initializer.Setup(x => x.InitializeAsync(description, token))
            .Callback(() => calls.Add(nameof(IMatchInitializer.InitializeAsync)))
            .ReturnsAsync(initialState.Object);

        var accessor = new MasterMatchLoadingContextAccessor(
            matches.Object,
            descriptions.Object,
            modules.Object,
            snapshots.Object,
            initializer.Object,
            Mock.Of<ILogger>());

        // Act
        var loading = accessor.GetContextAsync(new(matchId), token);
        var waitingForSave = !loading.IsCompleted;
        save.SetResult();
        var first = await loading.WaitAsync(token);
        var second = await accessor.GetContextAsync(new(matchId), token);
        var entityIds = first.Snapshot.Entities.Select(entity => entity.Id).ToArray();

        // Assert
        waitingForSave.Should().BeTrue();
        first.Profile.Should().BeSameAs(profile);
        first.Snapshot.Should().BeSameAs(stored);
        first.Snapshot.Should().BeEquivalentTo(new
        {
            MatchId = matchId,
            GameStatus = MatchStatus.Created,
            Version = MatchVersion.Default,
            LastEntityId = lastEntityId
        });
        first.Snapshot.Turns.Cycle.Should().BeEmpty();
        first.Snapshot.Turns.Queue.Should().BeEmpty();
        entityIds.Should().Equal(player.Id);
        second.Snapshot.Should().BeSameAs(first.Snapshot);
        calls.Should().Equal(
            nameof(IMatchesRepository.FindStatusAsync),
            "read description",
            nameof(IGameModulesCache.GetModuleAsync),
            nameof(IGameModule.GameProfile),
            "read snapshot",
            nameof(IMatchInitializer.InitializeAsync),
            "save snapshot",
            nameof(IMatchesRepository.FindStatusAsync),
            "read description",
            nameof(IGameModulesCache.GetModuleAsync),
            nameof(IGameModule.GameProfile),
            "read snapshot");
    }

    [Fact(DisplayName = "Cannot load without a request.")]
    [Trait("Category", "Unit")]
    public async Task CannotLoadWithoutRequestAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var accessor = new MasterMatchLoadingContextAccessor(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict),
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            Mock.Of<IGameModulesCache>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => accessor.GetContextAsync(null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>()
            .Which.ParamName.Should().Be("request");
    }

    [Fact(DisplayName = "Cannot read a snapshot or description for an aborted match.")]
    [Trait("Category", "Unit")]
    public async Task CannotLoadAbortedMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var statusReads = 0;

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => statusReads++)
            .ReturnsAsync(MatchStatus.Aborted);

        var accessor = new MasterMatchLoadingContextAccessor(
            matches.Object,
            Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict),
            Mock.Of<IGameModulesCache>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => accessor.GetContextAsync(new(matchId), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>();
        statusReads.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot use a snapshot when the description is missing.")]
    [Trait("Category", "Unit")]
    public async Task CannotLoadWithoutDescriptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var descriptionReads = 0;

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .ReturnsAsync(MatchStatus.Running);

        var descriptions = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        descriptions.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => descriptionReads++)
            .ReturnsAsync((MatchDescription?)null);

        var accessor = new MasterMatchLoadingContextAccessor(
            matches.Object,
            descriptions.Object,
            Mock.Of<IGameModulesCache>(MockBehavior.Strict),
            Mock.Of<IMatchSnapshotsRepository>(MockBehavior.Strict),
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => accessor.GetContextAsync(new(matchId), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>();
        descriptionReads.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot initialize or retry when reading the snapshot fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotLoadWhenSnapshotReadFailsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var description = new MatchDescription(
            matchId,
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);
        var profile = Mock.Of<IGameProfile>(MockBehavior.Strict);
        var failure = new IOException("Snapshot read failed.");
        var calls = new List<string>();

        var matches = new Mock<IMatchesRepository>(MockBehavior.Strict);
        matches.Setup(x => x.FindStatusAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchesRepository.FindStatusAsync)))
            .ReturnsAsync(MatchStatus.Running);

        var descriptions = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        descriptions.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read description"))
            .ReturnsAsync(description);

        var module = new Mock<IGameModule>(MockBehavior.Strict);
        module.SetupGet(x => x.GameProfile)
            .Callback(() => calls.Add(nameof(IGameModule.GameProfile)))
            .Returns(profile);

        var modules = new Mock<IGameModulesCache>(MockBehavior.Strict);
        modules.Setup(x => x.GetModuleAsync(description.GameTypeId, token))
            .Callback(() => calls.Add(nameof(IGameModulesCache.GetModuleAsync)))
            .ReturnsAsync(module.Object);

        var snapshots = new Mock<IMatchSnapshotsRepository>(MockBehavior.Strict);
        snapshots.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add("read snapshot"))
            .Returns(Task.FromException<IMatchSnapshot?>(failure));

        var accessor = new MasterMatchLoadingContextAccessor(
            matches.Object,
            descriptions.Object,
            modules.Object,
            snapshots.Object,
            Mock.Of<IMatchInitializer>(MockBehavior.Strict),
            Mock.Of<ILogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => accessor.GetContextAsync(new(matchId), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);
        calls.Should().Equal(
            nameof(IMatchesRepository.FindStatusAsync),
            "read description",
            nameof(IGameModulesCache.GetModuleAsync),
            nameof(IGameModule.GameProfile),
            "read snapshot");
    }
}
