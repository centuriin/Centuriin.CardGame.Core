using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;

/// <summary>
/// Selects the events handled by a configured match system.
/// </summary>
public interface IConfigurableSystem
{
    /// <summary>
    /// Gets the parent pipeline configuration to continue configuring systems.
    /// </summary>
    public IConfigurableGamePipeline Pipeline { get; }

    /// <summary>
    /// Registers the system's subscriptions for an event type.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The handled event type.
    /// </typeparam>
    /// <returns>
    /// This system configuration for further subscriptions.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The configuration is frozen, the event type is registered, or the system does not
    /// handle it.
    /// </exception>
    public IConfigurableSystem ForEvent<TEvent>()
        where TEvent : IMatchEvent;
}