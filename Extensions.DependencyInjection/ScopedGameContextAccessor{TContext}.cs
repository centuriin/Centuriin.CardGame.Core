using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Loads match context through a scoped keyed accessor.
/// </summary>
/// <typeparam name="TContext">
/// The match context type to load.
/// </typeparam>
internal sealed class ScopedGameContextAccessor<TContext> : IMatchContextAccessor<TContext>
    where TContext : IMatchContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Creates a <see cref="ScopedGameContextAccessor{TContext}"/>.
    /// </summary>
    /// <param name="scopeFactory">
    /// The service scope factory.
    /// </param>
    public ScopedGameContextAccessor(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    public async Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        using var scope = _scopeFactory.CreateScope();

        var scopedContextAccessor = scope.ServiceProvider
            .GetRequiredKeyedService<IMatchContextAccessor<TContext>>("scoped");

        var context = await scopedContextAccessor.GetContextAsync(matchId, token);

        return context;
    }
}
