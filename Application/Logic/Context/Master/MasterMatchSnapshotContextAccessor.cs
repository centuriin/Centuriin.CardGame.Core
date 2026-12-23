using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Loads or creates the match snapshot.
/// </summary>
public sealed class MasterMatchSnapshotContextAccessor :
    IMatchContextAccessor<MatchSnapshotContextRequest, MatchSnapshotContext>
{
    private readonly IMatchesRepository _matchesRepository;
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IMatchSnapshotsRepository _snapshotsRepository;
    private readonly IMatchInitializer _gameInitializer;
    private readonly ICoreLogger<MasterMatchSnapshotContextAccessor> _logger;

    /// <summary>
    /// Creates a <see cref="MasterMatchSnapshotContextAccessor"/>.
    /// </summary>
    /// <param name="matchesRepository">
    /// The repository for authoritative match status.
    /// </param>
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
    /// <paramref name="matchesRepository"/>, <paramref name="descriptionRepository"/>,
    /// <paramref name="snapshotsRepository"/>, <paramref name="gameInitializer"/>,
    /// or <paramref name="logger"/> is <see langword="null"/>.
    /// </exception>
    public MasterMatchSnapshotContextAccessor(
        IMatchesRepository matchesRepository,
        IMatchDescriptionRepository descriptionRepository,
        IMatchSnapshotsRepository snapshotsRepository,
        IMatchInitializer gameInitializer,
        ICoreLogger<MasterMatchSnapshotContextAccessor> logger)
    {
        ArgumentNullException.ThrowIfNull(matchesRepository);
        _matchesRepository = matchesRepository;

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
    /// The match was aborted, or neither a snapshot nor a description exists for it.
    /// </exception>
    public async Task<MatchSnapshotContext> GetContextAsync(
        MatchSnapshotContextRequest request,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var matchId = request.MatchId;

        if (await _matchesRepository.FindStatusAsync(matchId, token)
            is MatchStatus.Aborted)
        {
            throw new InvalidOperationException($"Match {matchId.Value} was aborted.");
        }

        var snapshot = await _snapshotsRepository.FindAsync(matchId, token);

        if (snapshot is not null)
        {
            _logger.LogDebug("State context loaded from match snapshot");

            return new(snapshot);
        }

        var description = await _descriptionRepository.FindAsync(matchId, token)
            ?? throw new InvalidOperationException(
                $"Can't find match description for match: {matchId.Value}");

        var context = await _gameInitializer.InitializeAsync(description, token);

        var initialSnapshot = new MatchSnapshot(
            description.MatchId,
            MatchStatus.Created,
            MatchVersion.Default,
            context.LastEntityId,
            new([], []),
            context.Entities);

        await _snapshotsRepository.AddOrUpdateSnapshotAsync(initialSnapshot, token);

        _logger.LogDebug("State context initialized and stored");

        return new(initialSnapshot);
    }
}