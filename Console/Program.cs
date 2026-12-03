using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Templates;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;
using Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using OpenTelemetry.Trace;

using Serilog;

using Drunkard = Centuriin.CardGame.Core.Drunkard;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

var description = new GameDescription(
    new(Guid.CreateVersion7()),
    new(1),
    new Drunkard.GameSettings(Drunkard.DeckType.Deck36),
    [PlayerId.System, new(Guid.NewGuid()), new(Guid.NewGuid())]);

builder.Services
    .AddOpenTelemetry()
        .WithTracing(x =>
            x.AddSource(Telemetry.ACTIVITY_SOURCE_NAME)
             .AddConsoleExporter())

    .Services
    .AddSerilog(x => x.ReadFrom.Configuration(builder.Configuration))

    .AddCardGameCore([new(description.GameTypeId, new Drunkard.GameModule())])
    .UseInMemoryStorage()

    .AddSingleton(description)
    .AddSingleton<IDecksRepository, DecksRepo>()
    .AddSingleton<IGameSnapshotsRepository, GameSnapshotRepo>()
    .AddSingleton<IGameDescriptionRepository, GameDescriptionRepo>()

    .AddSingleton<ConsoleMatch>()
    .AddSingleton<IApplicationHandler<GameRunningEvent>>(sp => sp.GetRequiredService<ConsoleMatch>())
    .AddSingleton<IApplicationHandler<NewGameEventsBatchCreatedEvent>>(sp => sp.GetRequiredService<ConsoleMatch>());

using var host = builder.Build();

await host.StartAsync();

try
{
    using var scope = host.Services.CreateScope();

    var gameModulesSetup = 
        scope.ServiceProvider.GetRequiredService<IGameModuleSetupService>();

    var startup = scope.ServiceProvider.GetRequiredService<IGameStartupService>();
    var sessions = scope.ServiceProvider.GetRequiredService<IGameSessionsCache>();
    var match = scope.ServiceProvider.GetRequiredService<ConsoleMatch>();

    await gameModulesSetup.SetupAsync(CancellationToken.None);

    var session = await startup.StartupGameAsync(description, CancellationToken.None);

    try
    {
        Console.WriteLine("Press any key to play a card, or Esc to exit.");

        while (!match.IsFinished && Console.ReadKey(intercept: true).Key != ConsoleKey.Escape)
        {
            await session.ExecuteAsync(
                new Drunkard.Commands.PlayCardCommand(session.GameId, match.ActivePlayer),
                CancellationToken.None);
        }
    }
    finally
    {
        await sessions.RemoveByGameIdAsync(session.GameId, CancellationToken.None);
    }
}
finally
{
    await host.StopAsync();
}

internal sealed class ConsoleMatch :
    IApplicationHandler<GameRunningEvent>,
    IApplicationHandler<NewGameEventsBatchCreatedEvent>
{
    private readonly GameId _gameId;
    private readonly IGameSnapshotsRepository _snapshots;
    private readonly ILogger<ConsoleMatch> _logger;

    private Dictionary<EntityId, PlayerId> _players = [];

    public PlayerId ActivePlayer { get; private set; }

    public bool IsFinished { get; private set; }

    public ConsoleMatch(
        GameDescription description,
        IGameSnapshotsRepository snapshots,
        ILogger<ConsoleMatch> logger)
    {
        _gameId = description.GameId;
        _snapshots = snapshots;
        _logger = logger;
    }

    public async Task HandleAsync(GameRunningEvent @event, CancellationToken token)
    {
        if (@event.GameId != _gameId)
        {
            return;
        }

        var snapshot = await _snapshots.FindAsync(@event.GameId, token)
            ?? throw new InvalidOperationException($"Missing initial entities for game {@event.GameId.Value}.");
        _players = snapshot.Entities.Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId != PlayerId.System)
            .ToDictionary(player => player.Id, player => player.Get<PlayerIdentifierComponent>().PlayerId);

        var turn = @event.InitialEventsBatch.OfType<TurnStartedEvent>().Single();
        ActivePlayer = _players[turn.PlayerId];
        _logger.LogInformation("First player {PlayerId} (entity {EntityId})", ActivePlayer.Value, turn.PlayerId.Value);
    }

    public Task HandleAsync(NewGameEventsBatchCreatedEvent @event, CancellationToken token)
    {
        if (@event.GameId != _gameId)
        {
            return Task.CompletedTask;
        }

        foreach (var gameEvent in @event.Batch.Events)
        {
            _logger.LogInformation("{GameEvent}", gameEvent);

            switch (gameEvent)
            {
                case TurnStartedEvent turn:
                    ActivePlayer = _players[turn.PlayerId];
                    _logger.LogInformation(
                        "Next player {PlayerId} (entity {EntityId})",
                        ActivePlayer.Value,
                        turn.PlayerId.Value);
                    break;

                case Drunkard.Events.GameWonEvent won:
                    IsFinished = true;
                    _logger.LogInformation(
                        "Match winner {PlayerId} (entity {EntityId})",
                        _players[won.WinnerId].Value,
                        won.WinnerId.Value);
                    break;

                case Drunkard.Events.GameDrawnEvent:
                    IsFinished = true;
                    _logger.LogInformation("Match ended in a draw");
                    break;
            }
        }

        return Task.CompletedTask;
    }
}

internal sealed class DecksRepo : IDecksRepository
{
    public Task<IReadOnlyCollection<CardTemplate>> GetDeckTemplatesAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var cards = DefaultCardTemplatesRepository.Templates36.Values
            .Where(template => template.Components.OfType<SuitComponent>().Single().Suit switch
            {
                CardSuit.Clubs => true,
                CardSuit.Diamonds => template.Components.OfType<RankComponent>().Single().Rank <= CardRank.Eight,
                _ => false
            })
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<CardTemplate>>(cards);
    }
}

internal sealed class GameDescriptionRepo : IGameDescriptionRepository
{
    private readonly GameDescription _description;

    public GameDescriptionRepo(GameDescription description)
    {
        _description = description;
    }

    public Task AddAsync(GameDescription gameDescription, CancellationToken token) => throw new NotImplementedException();

    public Task<GameDescription?> FindAsync(GameId gameId, CancellationToken token)
        => Task.FromResult<GameDescription?>(gameId == _description.GameId ? _description : null);
}

internal sealed class GameSnapshotRepo : IGameSnapshotsRepository
{
    private Snapshot? _snapshot = null;

    public Task AddAsync(
        GameId gameId,
        GameTypeId gameTypeId,
        IReadOnlyInitialStateContext stateContext,
        CancellationToken token)
    {
        _snapshot = new Snapshot()
        {
            GameId = gameId,
            TypeId = gameTypeId,
            Entities = stateContext.Entities,
        };

        return Task.CompletedTask;
    }

    public Task AddOrUpdateSnapshotAsync(IGame game, CancellationToken token) => throw new NotImplementedException();

    public Task<IGameSnapshot?> FindAsync(
        GameId gameId,
        CancellationToken token) => Task.FromResult<IGameSnapshot?>(_snapshot?.GameId == gameId ? _snapshot : null);

    private sealed class Snapshot : IGameSnapshot
    {
        public GameId GameId { get; set; }

        public GameTypeId TypeId { get; set; }

        public GameStatus GameStatus => GameStatus.Created;

        public GameVersion Version => GameVersion.Default;

        public required IReadOnlyEntitiesCollection Entities { get; init; }

        public EntityId LastEntityId => Entities.MaxBy(x => x.Id)?.Id
            ?? EntityId.Default;
    }
}
