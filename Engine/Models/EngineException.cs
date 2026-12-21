namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Reports an engine failure during game processing or configuration.
/// </summary>
public sealed class EngineException : Exception
{
    /// <summary>
    /// Creates an engine exception with the default message.
    /// </summary>
    public EngineException()
    {
    }

    /// <summary>
    /// Creates an engine exception with a message.
    /// </summary>
    /// <param name="message">
    /// The error message, or <see langword="null"/> for the default message.
    /// </param>
    public EngineException(string? message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates an engine exception with a cause.
    /// </summary>
    /// <param name="message">
    /// The error message, or <see langword="null"/> for the default message.
    /// </param>
    /// <param name="innerException">
    /// The cause, or <see langword="null"/> when none is available.
    /// </param>
    public EngineException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
