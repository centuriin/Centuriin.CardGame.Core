using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Console;

internal sealed class ConsoleMatchJournal :
    IApplicationHandler<GameRunningEvent>,
    IApplicationHandler<NewGameEventsBatchCreatedEvent>
{
    private readonly GameId _gameId;
    private readonly List<IGameEventsBatch> _batches = [];

    public IReadOnlyList<IGameEventsBatch> Batches => _batches;

    public ConsoleMatchJournal(GameDescription description)
    {
        ArgumentNullException.ThrowIfNull(description);
        _gameId = description.GameId;
    }

    public Task HandleAsync(GameRunningEvent @event, CancellationToken token) =>
        AppendAsync(@event.GameId, @event.InitialEventsBatch, token);

    public Task HandleAsync(NewGameEventsBatchCreatedEvent @event, CancellationToken token) =>
        AppendAsync(@event.GameId, @event.Batch, token);

    private Task AppendAsync(GameId gameId, IGameEventsBatch batch, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (gameId != _gameId)
        {
            return Task.CompletedTask;
        }

        var expectedVersion = _batches.Count + 1;
        if (batch.GameVersion.Value != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Expected recorded batch version {expectedVersion}, but received {batch.GameVersion.Value}.");
        }

        _batches.Add(batch);
        System.Console.WriteLine($"Saved event batch version {batch.GameVersion.Value}.");

        return Task.CompletedTask;
    }
}
