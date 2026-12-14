namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

/// <summary>
/// Initializes the data required by registered game modules.
/// </summary>
public interface IApplicationStarter
{
    /// <summary>
    /// Runs application startup for the registered game modules.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task StartAsync(CancellationToken token);
}