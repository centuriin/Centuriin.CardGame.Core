using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Loads a match context through a keyed accessor in a temporary scope.
/// </summary>
/// <typeparam name="TContext">
/// The match context type to load.
/// </typeparam>
internal sealed class ScopedGameContextAccessor<TContext> : IMatchContextAccessor<TContext>
    where TContext : IMatchContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Initializes a new <see cref="ScopedGameContextAccessor{TContext}"/> instance.
    /// </summary>
    /// <param name="scopeFactory">
    /// The factory used to create dependency injection scopes.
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
