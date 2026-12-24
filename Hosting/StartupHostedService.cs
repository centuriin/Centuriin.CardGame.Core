using Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Centuriin.CardGame.Core.Hosting;

internal sealed class StartupHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Creates the host service that runs application startup.
    /// </summary>
    /// <param name="scopeFactory">
    /// The factory for the startup service scope.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="scopeFactory"/> is <see langword="null"/>.
    /// </exception>
    public StartupHostedService(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var scope = _scopeFactory.CreateAsyncScope();

        var starter = scope.ServiceProvider.GetRequiredService<IApplicationStarter>();

        await starter.StartAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
