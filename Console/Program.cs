using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Console;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;
using Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using OpenTelemetry.Trace;

using Serilog;

using Drunkard = Centuriin.CardGame.Core.Drunkard;

var commandLimit = 10;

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

    .AddHostedService<StartupHostedService>()

    .AddSingleton(description)
    .AddSingleton<IGameSnapshotsRepository, GameSnapshotRepo>()
    .AddSingleton<IGameDescriptionRepository, GameDescriptionRepo>()

    .AddSingleton<ConsoleMatchJournal>()
    .AddSingleton<IApplicationHandler<GameRunningEvent>>(sp => 
        sp.GetRequiredService<ConsoleMatchJournal>())
    .AddSingleton<IApplicationHandler<NewGameEventsBatchCreatedEvent>>(sp => 
        sp.GetRequiredService<ConsoleMatchJournal>())

    .AddSingleton<ConsoleRestorationContextAccessor>()
    .AddSingleton<IGameContextAccessor<IRestorationContext>>(sp => sp.GetRequiredService<ConsoleRestorationContextAccessor>());

using var host = builder.Build();

await host.StartAsync();

try
{
    using var scope = host.Services.CreateScope();

    var gameRunner = scope.ServiceProvider.GetRequiredService<IGameRunner>();
    var sessions = scope.ServiceProvider.GetRequiredService<IGameSessionsCache>();
    var sessionFactory = scope.ServiceProvider.GetRequiredService<IGameSessionFactory>();
    var journal = scope.ServiceProvider.GetRequiredService<ConsoleMatchJournal>();
    var restoration = scope.ServiceProvider.GetRequiredService<ConsoleRestorationContextAccessor>();

    var session = await gameRunner.RunGameAsync(description, CancellationToken.None);
    
    MatchState originalState;
    var acceptedCommands = 0;

    try
    {
        while (acceptedCommands < commandLimit && session.State.Status is GameStatus.Running)
        {
            await PlayCardAsync(session);
            acceptedCommands++;
        }

        originalState = new MatchState(session);
    }
    finally
    {
        await sessions.RemoveByGameIdAsync(session.GameId, CancellationToken.None);
    }

    Console.WriteLine($"Accepted commands before restoration: {acceptedCommands}.");

    using var restored = await sessionFactory.CreateAsync(description, CancellationToken.None);

    foreach (var batch in journal.Batches)
    {
        restoration.SetBatch(restored.GameId, batch);

        await restored.RestoreAsync(CancellationToken.None);
        Console.WriteLine($"Restored event batch version {restored.Version.Value}.");
    }

    if (!originalState.HasSameValues(new MatchState(restored)))
    {
        throw new InvalidOperationException("Restored match state differs from the original state.");
    }

    Console.WriteLine($"Restored match state matches the original at version {restored.Version.Value} ({restored.State.Status}).");

    if (!Console.IsInputRedirected && restored.State.Status is GameStatus.Running)
    {
        Console.WriteLine("Press any key to play a card, or Esc to exit.");

        while (restored.State.Status is GameStatus.Running && Console.ReadKey(intercept: true).Key != ConsoleKey.Escape)
        {
            await PlayCardAsync(restored);
        }
    }

    if (restored.State.Status is GameStatus.Finished)
    {
        var outcome = journal.Batches[^1].Events.LastOrDefault(
            gameEvent => gameEvent is Drunkard.Events.GameWonEvent or Drunkard.Events.GameDrawnEvent);

        switch (outcome)
        {
            case Drunkard.Events.GameWonEvent won:
                var winner = restored.State.Entities.Get<Player>(won.WinnerId);
                var winnerId = winner.Get<PlayerIdentifierComponent>().PlayerId;

                Console.WriteLine($"Match winner {winnerId.Value} (entity {won.WinnerId.Value}).");
                break;

            case Drunkard.Events.GameDrawnEvent:
                Console.WriteLine("Match ended in a draw.");
                break;

            default:
                throw new InvalidOperationException("The finished match has no recorded outcome.");
        }
    }
}
finally
{
    await host.StopAsync();
}

return 0;

static async Task PlayCardAsync(IGameSession session)
{
    var previousVersion = session.Version;
    var state = session.State;
    var player = state.Entities.Get<Player>(state.TurnAutomat.ActivePlayer);
    var playerId = player.Get<PlayerIdentifierComponent>().PlayerId;

    await session.ExecuteAsync(
        new Drunkard.Commands.PlayCardCommand(session.GameId, playerId),
        CancellationToken.None);

    if (session.Version == previousVersion)
    {
        throw new InvalidOperationException($"PlayCard was declined for active player {playerId.Value}.");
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
