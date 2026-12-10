using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Engine;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Loads and creates an authoritative game in a dedicated dependency injection scope.
/// </summary>
internal sealed class ScopedGameSessionFactory : IGameSessionFactory
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// Initializes a new <see cref="ScopedGameSessionFactory"/> instance.
    /// </summary>
    /// <param name="serviceScopeFactory">
    /// The factory used to create a dedicated scope for each session.
    /// </param>
    public ScopedGameSessionFactory(
        IServiceScopeFactory serviceScopeFactory)
    {
        ArgumentNullException.ThrowIfNull(serviceScopeFactory);
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <inheritdoc/>
    public async Task<IGameSession> CreateAsync(
        GameDescription description,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);

        var scope = _serviceScopeFactory.CreateAsyncScope();

        try
        {
            var provider = scope.ServiceProvider;

            var factory =
                provider.GetRequiredKeyedService<IGameSessionFactory>("scoped");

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
