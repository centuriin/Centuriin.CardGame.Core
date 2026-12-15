using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MatchDescriptionsCreatorTests
{
    [Fact(DisplayName = "Accepts a description repository and a module proxy.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var repository = Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict);

        var modulable = Mock.Of<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);

        // Act
        var creator = new MatchDescriptionsCreator(repository, modulable);

        // Assert
        creator.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a description repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutRepository()
    {
        // Arrange
        var modulable = Mock.Of<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() =>
            new MatchDescriptionsCreator(null!, modulable));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a module proxy.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutModulable()
    {
        // Arrange
        var repository = Mock.Of<IMatchDescriptionRepository>(MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() =>
            new MatchDescriptionsCreator(repository, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Saves and returns the factory description once.")]
    [Trait("Category", "Unit")]
    public async Task SavesAndReturnsFactoryDescriptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        PlayerId[] players = [];

        var description = new MatchDescription(
            new(Guid.NewGuid()),
            gameTypeId,
            settings,
            players);

        var factory = new Mock<IMatchDescriptionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create(
                It.Is<MatchId>(id => id.Value != Guid.Empty),
                gameTypeId,
                settings,
                players))
            .Returns(description);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() => resolveCalls++)
            .ReturnsAsync(factory.Object);

        var saveCalls = new List<MatchDescription>();
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(description, token))
            .Callback<MatchDescription, CancellationToken>((item, _) =>
                saveCalls.Add(item))
            .Returns(Task.CompletedTask);

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var actual = await creator.CreateAsync(gameTypeId, settings, players, token);

        // Assert
        resolveCalls.Should().Be(1);
        saveCalls.Should().ContainSingle().Which.Should().BeSameAs(description);
        actual.Should().BeSameAs(description);
    }

    [Fact(DisplayName = "Supplies a new match identifier for each request.")]
    [Trait("Category", "Unit")]
    public async Task SuppliesUniqueMatchIdentifiersAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        PlayerId[] players = [];

        var description = new MatchDescription(
            new(Guid.NewGuid()),
            gameTypeId,
            settings,
            players);

        var createCalls = new List<MatchId>();
        var factory = new Mock<IMatchDescriptionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create(
                It.Is<MatchId>(id => id.Value != Guid.Empty),
                gameTypeId,
                settings,
                players))
            .Callback<MatchId, GameTypeId, IGameSettings, IReadOnlyList<PlayerId>>(
                (id, _, _, _) => createCalls.Add(id))
            .Returns(description);

        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .ReturnsAsync(factory.Object);

        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(description, token))
            .Returns(Task.CompletedTask);

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        await creator.CreateAsync(gameTypeId, settings, players, token);
        await creator.CreateAsync(gameTypeId, settings, players, token);

        // Assert
        createCalls.Should().HaveCount(2);
        createCalls.Should().OnlyContain(id => id.Value != Guid.Empty);
        createCalls.Should().OnlyHaveUniqueItems();
    }

    [Fact(DisplayName = "Passes original settings and three participants in order.")]
    [Trait("Category", "Unit")]
    public async Task PassesFixedParticipantsAndOriginalSettingsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        var first = new PlayerId(Guid.NewGuid());
        var second = new PlayerId(Guid.Empty);
        var third = new PlayerId(Guid.NewGuid());
        PlayerId[] players = [first, second, third];
        PlayerId[] expectedPlayers = [first, second, third];

        var description = new MatchDescription(
            new(Guid.NewGuid()),
            gameTypeId,
            settings,
            expectedPlayers);

        var createCalls = new List<(
            IGameSettings Settings,
            IReadOnlyList<PlayerId> Players)>();
        var factory = new Mock<IMatchDescriptionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create(
                It.Is<MatchId>(id => id.Value != Guid.Empty),
                gameTypeId,
                settings,
                expectedPlayers))
            .Callback<MatchId, GameTypeId, IGameSettings, IReadOnlyList<PlayerId>>(
                (_, _, originalSettings, participants) =>
                    createCalls.Add((originalSettings, participants)))
            .Returns(description);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() =>
            {
                resolveCalls++;
                players[0] = PlayerId.System;
            })
            .ReturnsAsync(factory.Object);

        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(description, token))
            .Returns(Task.CompletedTask);

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        await creator.CreateAsync(gameTypeId, settings, players, token);

        // Assert
        resolveCalls.Should().Be(1);

        var call = createCalls.Should().ContainSingle().Which;
        call.Settings.Should().BeSameAs(settings);
        call.Players.Should().Equal(expectedPlayers);
    }

    [Fact(DisplayName = "Rejects missing settings before resolving or saving.")]
    [Trait("Category", "Unit")]
    public async Task RejectsMissingSettingsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);

        var saveCalls = 0;
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(It.IsAny<MatchDescription>(), token))
            .Callback(() => saveCalls++)
            .Returns(Task.CompletedTask);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() => resolveCalls++)
            .Throws<InvalidOperationException>();

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            creator.CreateAsync(gameTypeId, null!, [], token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
        resolveCalls.Should().Be(0);
        saveCalls.Should().Be(0);
    }

    [Fact(DisplayName = "Rejects missing players before resolving or saving.")]
    [Trait("Category", "Unit")]
    public async Task RejectsMissingPlayersAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);

        var saveCalls = 0;
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(It.IsAny<MatchDescription>(), token))
            .Callback(() => saveCalls++)
            .Returns(Task.CompletedTask);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() => resolveCalls++)
            .Throws<InvalidOperationException>();

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            creator.CreateAsync(gameTypeId, settings, null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
        resolveCalls.Should().Be(0);
        saveCalls.Should().Be(0);
    }

    [Fact(DisplayName = "A cancelled request never resolves a factory or saves.")]
    [Trait("Category", "Unit")]
    public async Task DoesNotSaveCancelledRequestAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);

        var saveCalls = 0;
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(It.IsAny<MatchDescription>(), token))
            .Callback(() => saveCalls++)
            .Returns(Task.CompletedTask);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() => resolveCalls++)
            .Throws<InvalidOperationException>();

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            creator.CreateAsync(gameTypeId, settings, [], token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
        resolveCalls.Should().Be(0);
        saveCalls.Should().Be(0);
    }

    [Fact(DisplayName = "An unknown game prevents saving.")]
    [Trait("Category", "Unit")]
    public async Task DoesNotSaveUnknownGameAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);

        var resolveCalls = 0;
        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .Callback(() => resolveCalls++)
            .Throws<InvalidOperationException>();

        var saveCalls = 0;
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(It.IsAny<MatchDescription>(), token))
            .Callback(() => saveCalls++)
            .Returns(Task.CompletedTask);

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            creator.CreateAsync(gameTypeId, settings, [], token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        resolveCalls.Should().Be(1);
        saveCalls.Should().Be(0);
    }

    [Fact(DisplayName = "A factory rejection prevents saving.")]
    [Trait("Category", "Unit")]
    public async Task DoesNotSaveRejectedDescriptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(4);
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        PlayerId[] players =
        [
            PlayerId.System,
            new(Guid.NewGuid()),
            new(Guid.NewGuid())
        ];

        var createCalls = new List<IReadOnlyList<PlayerId>>();
        var factory = new Mock<IMatchDescriptionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create(
                It.Is<MatchId>(id => id.Value != Guid.Empty),
                gameTypeId,
                settings,
                players))
            .Callback<MatchId, GameTypeId, IGameSettings, IReadOnlyList<PlayerId>>(
                (_, _, _, participants) => createCalls.Add(participants))
            .Throws<ArgumentException>();

        var modulable = new Mock<IModulable<IMatchDescriptionFactory>>(
            MockBehavior.Strict);
        modulable.Setup(x => x.ResolveSingleAsync(gameTypeId, token))
            .ReturnsAsync(factory.Object);

        var saveCalls = 0;
        var repository = new Mock<IMatchDescriptionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.AddAsync(It.IsAny<MatchDescription>(), token))
            .Callback(() => saveCalls++)
            .Returns(Task.CompletedTask);

        var creator = new MatchDescriptionsCreator(repository.Object, modulable.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            creator.CreateAsync(gameTypeId, settings, players, token));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
        createCalls.Should().ContainSingle().Which.Should().Equal(players);
        saveCalls.Should().Be(0);
    }
}
