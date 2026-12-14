namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Delivers application events to their registered handlers.
/// </summary>
/// <typeparam name="TEvent">
/// The handled event type.
/// </typeparam>
public interface IApplicationDispatcher<TEvent>
{
    /// <summary>
    /// Delivers an event to the registered application handlers.
    /// </summary>
    /// <typeparam name="T">
    /// The concrete application event type.
    /// </typeparam>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <typeparamref name="T"/> differs from the event's runtime type.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task PublishAsync<T>(T @event, CancellationToken token)
        where T : TEvent;
}
