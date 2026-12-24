using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Loads match context through a scoped keyed accessor.
/// </summary>
/// <typeparam name="TRequest">
/// The request type that identifies the match.
/// </typeparam>
/// <typeparam name="TContext">
/// The match context type to load.
/// </typeparam>
internal sealed class ScopedGameContextAccessor<TRequest, TContext> :
    IMatchContextAccessor<TRequest, TContext>
    where TRequest : IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Creates a <see cref="ScopedGameContextAccessor{TRequest, TContext}"/>.
    /// </summary>
    /// <param name="scopeFactory">
    /// The service scope factory.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="scopeFactory"/> is <see langword="null"/>.
    /// </exception>
    public ScopedGameContextAccessor(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No scoped accessor is registered for the requested context type, or the
    /// returned context belongs to a different match.
    /// </exception>
    public async Task<TContext> GetContextAsync(TRequest request, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);

        token.ThrowIfCancellationRequested();

        using var scope = _scopeFactory.CreateScope();

        var scopedContextAccessor = scope.ServiceProvider
            .GetRequiredKeyedService<IMatchContextAccessor<TRequest, TContext>>(ServiceKeys.SCOPED);

        var context = await scopedContextAccessor.GetContextAsync(request, token);

        if (context.MatchId != request.MatchId)
        {
            throw new InvalidOperationException(
                $"Context belongs to match {context.MatchId.Value}," +
                $" but the request targets match {request.MatchId.Value}.");
        }

        return context;
    }
}
