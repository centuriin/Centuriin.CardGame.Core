namespace Centuriin.CardGame.Core.Application.Logic;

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
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task HandleAsync(TEvent @event, CancellationToken token);
}
