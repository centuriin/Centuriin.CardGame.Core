namespace Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;

/// <summary>
/// Logs engine diagnostics.
/// </summary>
public interface ICoreLogger
{
    /// <summary>
    /// Checks whether messages at the supplied severity are enabled.
    /// </summary>
    /// <param name="logLevel">
    /// The severity of the diagnostic message.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the severity is enabled.
    /// </returns>
    public bool IsEnabled(LogLevel logLevel);

    /// <summary>
    /// Writes an error message.
    /// </summary>
    /// <param name="exception">
    /// Exception.
    /// </param>
    /// <param name="message">
    /// The message template.
    /// </param>
    /// <param name="args">
    /// The message arguments.
    /// </param>
    public void LogError(Exception exception, string message, params object[] args);

    /// <summary>
    /// Writes a warning message.
    /// </summary>
    /// <param name="message">
    /// The message template.
    /// </param>
    /// <param name="args">
    /// The message arguments.
    /// </param>
    public void LogWarning(string message, params object[] args);

    /// <summary>
    /// Writes an informational message.
    /// </summary>
    /// <param name="message">
    /// The message template.
    /// </param>
    /// <param name="args">
    /// The message arguments.
    /// </param>
    public void LogInformation(string message, params object[] args);

    /// <summary>
    /// Writes a debug message.
    /// </summary>
    /// <param name="message">
    /// The message template.
    /// </param>
    /// <param name="args">
    /// The message arguments.
    /// </param>
    public void LogDebug(string message, params object[] args);

    /// <summary>
    /// Writes a trace message.
    /// </summary>
    /// <param name="message">
    /// The message template.
    /// </param>
    /// <param name="args">
    /// The message arguments.
    /// </param>
    public void LogTrace(string message, params object[] args);
}