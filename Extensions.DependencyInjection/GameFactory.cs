using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates match instances through the match-scoped service provider.
/// </summary>
internal sealed class GameFactory : IMatchFactory
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a <see cref="GameFactory"/>.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider for dependencies.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceProvider"/> is <see langword="null"/>.
    /// </exception>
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
