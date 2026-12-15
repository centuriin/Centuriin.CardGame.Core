using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Loads the profile associated with a match.
/// </summary>
public sealed class MasterGameProfileContextAccessor :
    IMatchContextAccessor<IGameProfileContext>
{
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IGameModulesCache _profilesRepository;

    /// <summary>
    /// Creates a <see cref="MasterGameProfileContextAccessor"/>.
    /// </summary>
    /// <param name="descriptionRepository">
    /// The repository used to find the match's type.
    /// </param>
    /// <param name="profilesRepository">
    /// The cache of modules that supply game profiles.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="descriptionRepository"/> or <paramref name="profilesRepository"/>
    /// is <see langword="null"/>.
    /// </exception>
    public MasterGameProfileContextAccessor(
        IMatchDescriptionRepository descriptionRepository,
        IGameModulesCache profilesRepository)
    {
        ArgumentNullException.ThrowIfNull(descriptionRepository);
        _descriptionRepository = descriptionRepository;

        ArgumentNullException.ThrowIfNull(profilesRepository);
        _profilesRepository = profilesRepository;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// The match description or its game module is missing.
    /// </exception>
    public async Task<IGameProfileContext> GetContextAsync(
        MatchId matchId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var description = await _descriptionRepository.FindAsync(matchId, token)
            ?? throw new InvalidOperationException(
                $"Can't find description for match {matchId.Value}.");

        var module = await _profilesRepository.GetModuleAsync(
            description.GameTypeId,
            token);

        return new Context
        {
            MatchId = matchId,
            Profile = module.GameProfile
        };
    }

    /// <summary>
    /// Carries the profile selected for a match.
    /// </summary>
    private sealed class Context : IGameProfileContext
    {
        /// <inheritdoc/>
        public required MatchId MatchId { get; init; }

        /// <inheritdoc/>
        public required IGameProfile Profile { get; init; }
    }
}
