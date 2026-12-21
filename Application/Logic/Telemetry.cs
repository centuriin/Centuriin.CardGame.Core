using System.Diagnostics;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Traces sessions, match startup, and commands.
/// </summary>
public static class Telemetry
{
    /// <summary>
    /// The activity source name used to subscribe to engine instrumentation.
    /// </summary>
    public const string ACTIVITY_SOURCE_NAME = "Centuriin.CardGame.Core.Engine";

    private static ActivitySource Source { get; } =
        new ActivitySource(ACTIVITY_SOURCE_NAME);

    /// <summary>
    /// Traces the lifetime of a match session.
    /// </summary>
    /// <param name="session">
    /// The match session.
    /// </param>
    /// <returns>
    /// The activity, or <see langword="null"/> if no listener requests it.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="session"/> is <see langword="null"/>.
    /// </exception>
    internal static Activity? StartMatchSessionActivity(IMatchSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var activity = Source.StartActivity(
            "MatchSession",
            ActivityKind.Internal);

        activity?.SetTag("match.id", session.MatchId.Value);

        return activity;
    }

    /// <summary>
    /// Traces command execution under the session activity.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <param name="context">
    /// The parent trace context.
    /// </param>
    /// <returns>
    /// The activity, or <see langword="null"/> if no listener requests it.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    internal static IDisposable? StartCommandActivity(ICommand command, ActivityContext context)
    {
        ArgumentNullException.ThrowIfNull(command);

        var activity = Source.StartActivity(
            "ExecuteCommand",
            ActivityKind.Internal,
            parentContext: context);

        activity?.SetTag("command.type", command.GetType().Name);
        activity?.SetTag("match.id", command.MatchId.Value);
        activity?.SetTag("actor.id", command.Actor.Value);

        return activity;
    }

    /// <summary>
    /// Traces match startup under the session activity.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="context">
    /// The parent trace context.
    /// </param>
    /// <returns>
    /// The activity, or <see langword="null"/> if no listener requests it.
    /// </returns>
    internal static IDisposable? StartMatchActivity(
        MatchId matchId,
        ActivityContext context)
    {
        var activity = Source.StartActivity(
            "StartMatch",
            ActivityKind.Internal,
            parentContext: context);

        activity?.SetTag("match.id", matchId.Value);

        return activity;
    }
}
