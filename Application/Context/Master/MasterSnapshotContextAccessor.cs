using Centuriin.CardGame.Core.Application.Initialization;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Context.Master;

/// <summary>
/// Loads entity state from a snapshot or initializes and stores the initial entities.
/// </summary>
public sealed class MasterSnapshotContextAccessor :
    IGameContextAccessor<IGameSnapshotContext>
{
    private readonly IGameDescriptionRepository _descriptionRepository;
    private readonly IGameSnapshotsRepository _snapshotsRepository;
    private readonly IGameInitializer _gameInitializer;
    private readonly ICoreLogger<MasterSnapshotContextAccessor> _logger;

    /// <summary>
    /// Initializes a new <see cref="MasterSnapshotContextAccessor"/> instance.
    /// </summary>
    /// <param name="descriptionRepository">
    /// The repository used to retrieve game descriptions.
    /// </param>
    /// <param name="snapshotsRepository">
    /// The repository used to load and store snapshots.
    /// </param>
    /// <param name="gameInitializer">
    /// The module adapter used to resolve the game initializer.
    /// </param>
    /// <param name="logger">
    /// The logger used for diagnostics.
    /// </param>
    public MasterSnapshotContextAccessor(
        IGameDescriptionRepository descriptionRepository,
        IGameSnapshotsRepository snapshotsRepository,
        IGameInitializer gameInitializer,
        ICoreLogger<MasterSnapshotContextAccessor> logger)
    {
        ArgumentNullException.ThrowIfNull(descriptionRepository);
        _descriptionRepository = descriptionRepository;

        ArgumentNullException.ThrowIfNull(snapshotsRepository);
        _snapshotsRepository = snapshotsRepository;

        ArgumentNullException.ThrowIfNull(gameInitializer);
        _gameInitializer = gameInitializer;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IGameSnapshotContext> GetContextAsync(
        GameId gameId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var snapshot = await _snapshotsRepository.FindAsync(gameId, token);

        if (snapshot is not null)
        {
            _logger.LogDebug("State context loaded from game snapshot");

            return new Context
            {
                GameId = gameId,
                Snapshot = snapshot,
            };
        }

        var description = await _descriptionRepository.FindAsync(gameId, token)
            ?? throw new InvalidOperationException(
                $"Can't find game description for game: {gameId.Value}");

        var context = await _gameInitializer.InitializeAsync(description, token);

        var initialSnapshot = new GameSnapshot(
            description.GameId,
            description.GameTypeId,
            GameStatus.Created,
            GameVersion.Default,
            context.LastEntityId,
            new([], []),
            context.Entities);

        await _snapshotsRepository.AddOrUpdateSnapshotAsync(initialSnapshot, token);

        _logger.LogDebug("State context initialized and stored");

        return new Context
        {
            GameId = gameId,
            Snapshot = initialSnapshot
        };
    }

    private sealed class Context : IGameSnapshotContext
    {
        public required GameId GameId { get; init; }

        public required IGameSnapshot Snapshot { get; init; }
    }
}