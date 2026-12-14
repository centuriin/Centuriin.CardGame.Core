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
    IMatchContextAccessor<IMatchSnapshotContext>
{
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IMatchSnapshotsRepository _snapshotsRepository;
    private readonly IMatchInitializer _gameInitializer;
    private readonly ICoreLogger<MasterSnapshotContextAccessor> _logger;

    /// <summary>
    /// Initializes a new <see cref="MasterSnapshotContextAccessor"/> instance.
    /// </summary>
    /// <param name="descriptionRepository">
    /// The repository used to retrieve match descriptions.
    /// </param>
    /// <param name="snapshotsRepository">
    /// The repository used to load and store snapshots.
    /// </param>
    /// <param name="gameInitializer">
    /// The module adapter used to resolve the match initializer.
    /// </param>
    /// <param name="logger">
    /// The logger used for diagnostics.
    /// </param>
    public MasterSnapshotContextAccessor(
        IMatchDescriptionRepository descriptionRepository,
        IMatchSnapshotsRepository snapshotsRepository,
        IMatchInitializer gameInitializer,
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
    public async Task<IMatchSnapshotContext> GetContextAsync(
        MatchId matchId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var snapshot = await _snapshotsRepository.FindAsync(matchId, token);

        if (snapshot is not null)
        {
            _logger.LogDebug("State context loaded from match snapshot");

            return new Context
            {
                MatchId = matchId,
                Snapshot = snapshot,
            };
        }

        var description = await _descriptionRepository.FindAsync(matchId, token)
            ?? throw new InvalidOperationException(
                $"Can't find match description for match: {matchId.Value}");

        var context = await _gameInitializer.InitializeAsync(description, token);

        var initialSnapshot = new MatchSnapshot(
            description.MatchId,
            description.GameTypeId,
            MatchStatus.Created,
            MatchVersion.Default,
            context.LastEntityId,
            new([], []),
            context.Entities);

        await _snapshotsRepository.AddOrUpdateSnapshotAsync(initialSnapshot, token);

        _logger.LogDebug("State context initialized and stored");

        return new Context
        {
            MatchId = matchId,
            Snapshot = initialSnapshot
        };
    }

    private sealed class Context : IMatchSnapshotContext
    {
        public required MatchId MatchId { get; init; }

        public required IMatchSnapshot Snapshot { get; init; }
    }
}