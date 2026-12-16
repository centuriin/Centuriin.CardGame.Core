using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Loads the profile associated with a match.
/// </summary>
public sealed class MasterMatchGameProfileContextAccessor :
    IMatchContextAccessor<MatchGameProfileContextRequest, MatchGameProfileContext>
{
    private readonly IMatchDescriptionRepository _descriptionRepository;
    private readonly IGameModulesCache _profilesRepository;

    /// <summary>
    /// Creates a <see cref="MasterMatchGameProfileContextAccessor"/>.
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
    public MasterMatchGameProfileContextAccessor(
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
    public async Task<MatchGameProfileContext> GetContextAsync(
        MatchGameProfileContextRequest request,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var description = await _descriptionRepository.FindAsync(request.MatchId, token)
            ?? throw new InvalidOperationException(
                $"Can't find description for match {request.MatchId.Value}.");

        var module = await _profilesRepository.GetModuleAsync(
            description.GameTypeId,
            token);

        return new(request.MatchId, module.GameProfile);
    }
}
