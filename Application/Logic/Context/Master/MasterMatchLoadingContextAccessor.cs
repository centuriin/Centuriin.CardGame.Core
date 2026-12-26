using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Loads the match profile and loads or creates its snapshot.
/// </summary>
public sealed class MasterMatchLoadingContextAccessor :
    IMatchContextAccessor<MatchLoadingContextRequest, MatchLoadingContext>
{
    private readonly IMatchesRepository _matchesRepository;
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IGameModulesCache _modulesCache;
    private readonly IMatchSnapshotsRepository _snapshotsRepository;
    private readonly IMatchInitializer _matchInitializer;
    private readonly ICoreLogger<MasterMatchLoadingContextAccessor> _logger;

    /// <summary>
    /// Creates a <see cref="MasterMatchLoadingContextAccessor"/>.
    /// </summary>
    /// <param name="matchesRepository">
    /// The repository for authoritative match status.
    /// </param>
    /// <param name="descriptionRepository">
    /// The match description repository.
    /// </param>
    /// <param name="modulesCache">
    /// The cache of modules that supply game profiles.
    /// </param>
    /// <param name="snapshotsRepository">
    /// The snapshot repository.
    /// </param>
    /// <param name="matchInitializer">
    /// The initializer used to create entities when no snapshot is stored.
    /// </param>
    /// <param name="logger">
    /// The diagnostic logger.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="matchesRepository"/>, <paramref name="descriptionRepository"/>,
    /// <paramref name="modulesCache"/>, <paramref name="snapshotsRepository"/>,
    /// <paramref name="matchInitializer"/>, or <paramref name="logger"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MasterMatchLoadingContextAccessor(
        IMatchesRepository matchesRepository,
        IMatchDescriptionRepository descriptionRepository,
        IGameModulesCache modulesCache,
        IMatchSnapshotsRepository snapshotsRepository,
        IMatchInitializer matchInitializer,
        ICoreLogger<MasterMatchLoadingContextAccessor> logger)
    {
        ArgumentNullException.ThrowIfNull(matchesRepository);
        _matchesRepository = matchesRepository;

        ArgumentNullException.ThrowIfNull(descriptionRepository);
        _descriptionRepository = descriptionRepository;

        ArgumentNullException.ThrowIfNull(modulesCache);
        _modulesCache = modulesCache;

        ArgumentNullException.ThrowIfNull(snapshotsRepository);
        _snapshotsRepository = snapshotsRepository;

        ArgumentNullException.ThrowIfNull(matchInitializer);
        _matchInitializer = matchInitializer;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The match was aborted, or its description or game module is missing.
    /// </exception>
    public async Task<MatchLoadingContext> GetContextAsync(
        MatchLoadingContextRequest request,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);

        token.ThrowIfCancellationRequested();

        var matchId = request.MatchId;

        if (await _matchesRepository.FindStatusAsync(matchId, token)
            is MatchStatus.Aborted)
        {
            throw new InvalidOperationException($"Match {matchId.Value} was aborted.");
        }

        var description = await _descriptionRepository.FindAsync(matchId, token)
            ?? throw new InvalidOperationException(
                $"Can't find description for match {matchId.Value}.");

        var module = await _modulesCache.GetModuleAsync(description.GameTypeId, token);
        var profile = module.GameProfile;

        var snapshot = await _snapshotsRepository.FindAsync(matchId, token);
        if (snapshot is not null)
        {
            _logger.LogDebug("State context loaded from match snapshot");

            return new(profile, snapshot);
        }

        var initialState = await _matchInitializer.InitializeAsync(description, token);

        var initialSnapshot = new MatchSnapshot(
            description.MatchId,
            MatchStatus.Created,
            MatchVersion.Default,
            initialState.LastEntityId,
            new([], []),
            initialState.Entities);

        await _snapshotsRepository.AddOrUpdateSnapshotAsync(initialSnapshot, token);

        _logger.LogDebug("State context initialized and stored");

        return new(profile, initialSnapshot);
    }
}
