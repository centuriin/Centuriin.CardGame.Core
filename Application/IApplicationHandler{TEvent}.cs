namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Handles an application event asynchronously.
/// </summary>
/// <typeparam name="TEvent">
/// The handled event type.
/// </typeparam>
public interface IApplicationHandler<in TEvent>
{
    /// <summary>
    /// Handles an application notification.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    public Task HandleAsync(TEvent @event, CancellationToken token);
}
