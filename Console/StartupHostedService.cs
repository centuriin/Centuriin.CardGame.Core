using Centuriin.CardGame.Core.Application.Modulation.Startup;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Centuriin.CardGame.Core.Console;

internal sealed class StartupHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public StartupHostedService(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var starter = scope.ServiceProvider.GetRequiredService<IApplicationStarter>();

        await starter.StartAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
