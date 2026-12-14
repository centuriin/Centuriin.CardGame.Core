namespace Centuriin.CardGame.Core.Engine.Logic.Events;

/// <summary>
/// Combines reading and writing queued domain events.
/// </summary>
public interface IMatchEventBus : IMatchEventBusReader, IMatchEventBusWriter;