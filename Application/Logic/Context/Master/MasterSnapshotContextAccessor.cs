using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Loads or creates the match snapshot.
/// </summary>
public sealed class MasterSnapshotContextAccessor :
    IMatchContextAccessor<IMatchSnapshotContext>
{
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IMatchSnapshotsRepository _snapshotsRepository;
    private readonly IMatchInitializer _gameInitializer;
    private readonly ICoreLogger<MasterSnapshotContextAccessor> _logger;

    /// <summary>
    /// Creates a <see cref="MasterSnapshotContextAccessor"/>.
    /// </summary>
    /// <param name="descriptionRepository">
    /// The match description repository.
    /// </param>
    /// <param name="snapshotsRepository">
    /// The snapshot repository.
    /// </param>
    /// <param name="gameInitializer">
    /// The initializer used to create entities when no snapshot is stored.
    /// </param>
    /// <param name="logger">
    /// The diagnostic logger.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="descriptionRepository"/>, <paramref name="snapshotsRepository"/>,
    /// <paramref name="gameInitializer"/>, or <paramref name="logger"/> is
    /// <see langword="null"/>.
    /// </exception>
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
    /// <exception cref="InvalidOperationException">
    /// Neither a snapshot nor a description exists for the match.
    /// </exception>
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