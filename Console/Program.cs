using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Console;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Hosting;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenTelemetry.Trace;

using Serilog;

using Drunkard = Centuriin.CardGame.Core.Drunkard;

var commandLimit = 10;
var drunkardGameTypeId = new GameTypeId(1);

var builder = GameHost.CreateMasterBuilder(options => 
    options
        .AddModule(drunkardGameTypeId, new Drunkard.GameModule())
        .UseInMemoryStorage());

builder.Configuration.AddJsonFile(
    Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
    optional: false);

builder.Services.AddSerilog(logger => logger.ReadFrom.Configuration(builder.Configuration));

if (args.Contains("--trace", StringComparer.Ordinal))
{
    builder.Services
        .AddOpenTelemetry()
        .WithTracing(tracing => tracing
            .AddSource(Telemetry.ACTIVITY_SOURCE_NAME)
            .AddConsoleExporter());
}

builder.Services
    .AddSingleton<ConsoleMatchJournal>()
    .AddSingleton<IApplicationHandler<MatchRunningEvent>>(sp =>
        sp.GetRequiredService<ConsoleMatchJournal>())
    .AddSingleton<IApplicationHandler<NewMatchEventsBatchCreatedEvent>>(sp =>
        sp.GetRequiredService<ConsoleMatchJournal>());

using var host = builder.Build();

await host.StartAsync();

try
{
    using var scope = host.Services.CreateScope();

    var descriptionsCreator = scope.ServiceProvider.GetRequiredService<IMatchDescriptionsCreator>();
    var sessionsManager = scope.ServiceProvider.GetRequiredService<IMatchSessionManager>();
    var eventsRepository = scope.ServiceProvider.GetRequiredService<IMatchEventsRepository>();

    var description = await descriptionsCreator.CreateAsync(
        drunkardGameTypeId,
        new Drunkard.GameSettings(Drunkard.DeckType.Deck36),
        [new(Guid.NewGuid()), new(Guid.NewGuid())],
        CancellationToken.None);

    var session = await sessionsManager.OpenAsync(description.MatchId, CancellationToken.None);

    MatchState originalState;
    var acceptedCommands = 0;

    try
    {
        if (session.State.Status is MatchStatus.Created)
        {
            await session.StartAsync(CancellationToken.None);
        }

        while (acceptedCommands < commandLimit && session.State.Status is MatchStatus.Running)
        {
            await PlayCardAsync(session);
            acceptedCommands++;
        }

        originalState = new MatchState(session);
    }
    finally
    {
        await CloseIfActiveAsync(sessionsManager, session);
    }

    Console.WriteLine($"Accepted commands before restoration: {acceptedCommands}.");

    var restored = await sessionsManager.OpenAsync(description.MatchId, CancellationToken.None);

    try
    {
        if (!originalState.HasSameValues(new MatchState(restored)))
        {
            throw new InvalidOperationException("Restored match state differs from the original state.");
        }

        var history = await eventsRepository.ReadAfterAsync(
            restored.MatchId,
            MatchVersion.Default,
            CancellationToken.None);

        if (history.Count != acceptedCommands + 1)
        {
            throw new InvalidOperationException("Unexpected number of recorded batches after restoration.");
        }

        Console.WriteLine($"Restored match state matches the original at version {restored.Version.Value} ({restored.State.Status}).");

        if (!Console.IsInputRedirected && restored.State.Status is MatchStatus.Running)
        {
            Console.WriteLine("Press any key to play a card, or Esc to exit.");

            while (restored.State.Status is MatchStatus.Running && Console.ReadKey(intercept: true).Key != ConsoleKey.Escape)
            {
                await PlayCardAsync(restored);
            }
        }

        if (restored.State.Status is MatchStatus.Finished)
        {
            await PrintOutcomeAsync(restored, eventsRepository);
        }
    }
    finally
    {
        await CloseIfActiveAsync(sessionsManager, restored);
    }
}
finally
{
    await host.StopAsync();
}

return 0;

static async Task CloseIfActiveAsync(
    IMatchSessionManager manager,
    IMatchSession session)
{
    if (ReferenceEquals(
            await manager.FindAsync(session.MatchId, CancellationToken.None),
            session))
    {
        await manager.CloseAsync(session.MatchId, CancellationToken.None);
    }
}

static async Task PlayCardAsync(IMatchSession session)
{
    var state = session.State;
    var player = state.Entities.Get<Player>(state.TurnAutomat.ActivePlayer);
    var playerId = player.Get<PlayerIdentifierComponent>().PlayerId;

    var result = await session.ExecuteAsync(
        new Drunkard.Commands.PlayCardCommand(session.MatchId, playerId),
        CancellationToken.None);

    switch (result.Status)
    {
        case CommandStatus.Executed:
            return;

        case CommandStatus.Rejected:
            throw new InvalidOperationException(
                $"PlayCard was declined for active player {playerId.Value}.");

        case CommandStatus.Prepared:
            throw new InvalidOperationException(
                "PlayCard was prepared on a session configured to run as the host.");

        default:
            throw new InvalidOperationException(
                $"PlayCard returned an unsupported status: {result.Status}.");
    }
}

static async Task PrintOutcomeAsync(IMatchSession session, IMatchEventsRepository eventsRepository)
{
    var history = await eventsRepository.ReadAfterAsync(
        session.MatchId,
        new(session.Version.Value - 1),
        CancellationToken.None);

    var finalBatch = history.Single();
    var outcome = finalBatch.Events.LastOrDefault(
        gameEvent => gameEvent is Drunkard.Events.MatchWonEvent or Drunkard.Events.MatchDrawnEvent);

    switch (outcome)
    {
        case Drunkard.Events.MatchWonEvent won:
            var winner = session.State.Entities.Get<Player>(won.WinnerId);
            var winnerId = winner.Get<PlayerIdentifierComponent>().PlayerId;

            Console.WriteLine($"Match winner {winnerId.Value} (entity {won.WinnerId.Value}).");
            break;

        case Drunkard.Events.MatchDrawnEvent:
            Console.WriteLine("Match ended in a draw.");
            break;

        default:
            throw new InvalidOperationException("The finished match has no recorded outcome.");
    }
}
