namespace Centuriin.CardGame.Core.Application;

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
    /// <remarks>
    /// Use the event's concrete runtime type.
    /// </remarks>
    public Task PublishAsync<T>(T @event, CancellationToken token)
        where T : TEvent;
}
