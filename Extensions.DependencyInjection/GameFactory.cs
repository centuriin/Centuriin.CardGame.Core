using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates match instances through the match-scoped service provider.
/// </summary>
internal sealed class GameFactory : IMatchFactory
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes a new <see cref="GameFactory"/> instance.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider used to create dependencies.
    /// </param>
    public GameFactory(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public IMatch Create<TGame>(MatchId matchId, GameTypeId typeId)
        where TGame : IMatch
        => ActivatorUtilities.CreateInstance<TGame>(
            _serviceProvider,
            matchId,
            typeId);
}
