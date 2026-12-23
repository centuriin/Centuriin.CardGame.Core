using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Records the aborted status of an authoritative match.
/// </summary>
public sealed class MasterMatchAbortedHandler : IApplicationHandler<MatchAbortedEvent>
{
    private readonly IMatchesRepository _matchesRepository;

    /// <summary>
    /// Creates a handler that records authoritative match aborts.
    /// </summary>
    /// <param name="matchesRepository">
    /// The repository for authoritative match status.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="matchesRepository"/> is <see langword="null"/>.
    /// </exception>
    public MasterMatchAbortedHandler(IMatchesRepository matchesRepository)
    {
        ArgumentNullException.ThrowIfNull(matchesRepository);
        _matchesRepository = matchesRepository;
    }

    /// <inheritdoc/>
    public Task HandleAsync(MatchAbortedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return _matchesRepository.UpdateStatusAsync(
            @event.MatchId,
            MatchStatus.Aborted,
            token);
    }
}
