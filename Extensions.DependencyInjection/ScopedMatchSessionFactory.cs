using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates and loads a session in its own service scope.
/// </summary>
internal sealed class ScopedMatchSessionFactory : IOwnedMatchSessionFactory
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// Creates a <see cref="ScopedMatchSessionFactory"/>.
    /// </summary>
    /// <param name="serviceScopeFactory">
    /// The factory used to create a dedicated scope for each session.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceScopeFactory"/> is <see langword="null"/>.
    /// </exception>
    public ScopedMatchSessionFactory(
        IServiceScopeFactory serviceScopeFactory)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// No scoped match session factory is registered.
    /// </exception>
    public async Task<IOwnedMatchSession> CreateAsync(
        MatchId matchId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var scope = _serviceScopeFactory.CreateAsyncScope();

        try
        {
            var provider = scope.ServiceProvider;

            var factory =
                provider.GetRequiredKeyedService<IOwnedMatchSessionFactory>(ServiceKeys.SCOPED);

            var session = new ScopedMatchSession(
                scope,
                await factory.CreateAsync(matchId, token));

            return session;
        }
        catch
        {
            await scope.DisposeAsync();
            throw;
        }
    }
}
