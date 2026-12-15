using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Creates and loads a session in its own service scope.
/// </summary>
internal sealed class ScopedGameSessionFactory : IMatchSessionFactory
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// Creates a <see cref="ScopedGameSessionFactory"/>.
    /// </summary>
    /// <param name="serviceScopeFactory">
    /// The factory used to create a dedicated scope for each session.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceScopeFactory"/> is <see langword="null"/>.
    /// </exception>
    public ScopedGameSessionFactory(
        IServiceScopeFactory serviceScopeFactory)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No scoped match session factory is registered.
    /// </exception>
    public async Task<IMatchSession> CreateAsync(
        MatchDescription description,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);

        var scope = _serviceScopeFactory.CreateAsyncScope();

        try
        {
            var provider = scope.ServiceProvider;

            var factory =
                provider.GetRequiredKeyedService<IMatchSessionFactory>("scoped");

            var session = new ScopedGameSession(
                scope,
                await factory.CreateAsync(description, token));

            return session;
        }
        catch
        {
            await scope.DisposeAsync();
            throw;
        }
    }
}
