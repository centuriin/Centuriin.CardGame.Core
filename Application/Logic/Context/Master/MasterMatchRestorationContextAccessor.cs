using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Reads recorded batches after the requested version.
/// </summary>
public sealed class MasterMatchRestorationContextAccessor :
    IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>
{
    private readonly IMatchEventsRepository _eventsRepository;

    /// <summary>
    /// Creates a <see cref="MasterMatchRestorationContextAccessor"/>.
    /// </summary>
    /// <param name="eventsRepository">
    /// The repository that stores recorded match events.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="eventsRepository"/> is <see langword="null"/>.
    /// </exception>
    public MasterMatchRestorationContextAccessor(IMatchEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The stored history has duplicate or nonconsecutive versions.
    /// </exception>
    public async Task<MatchRestorationContext> GetContextAsync(
        MatchRestorationContextRequest request,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);

        token.ThrowIfCancellationRequested();

        return new(
            request.MatchId,
            await _eventsRepository.ReadAfterAsync(
                request.MatchId,
                request.AfterVersion,
                token));
    }
}
