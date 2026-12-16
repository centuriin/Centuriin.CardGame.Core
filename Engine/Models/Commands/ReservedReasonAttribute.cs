namespace Centuriin.CardGame.Core.Engine.Models.Commands;

/// <summary>
/// Reserves reason codes in the decorated class and all derived classes.
/// </summary>
/// <remarks>
/// Reflection includes inherited reservations when inheritance is requested.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class ReservedReasonAttribute : Attribute
{
    /// <summary>
    /// Gets the inclusive lower bound.
    /// </summary>
    public int First { get; }

    /// <summary>
    /// Gets the inclusive upper bound.
    /// </summary>
    public int Last { get; }

    /// <summary>
    /// Reserves one reason code.
    /// </summary>
    /// <param name="code">The reason code to reserve.</param>
    public ReservedReasonAttribute(int code)
        : this(code, code) { }

    /// <summary>
    /// Reserves an inclusive interval of reason codes.
    /// </summary>
    /// <param name="first">The inclusive lower bound.</param>
    /// <param name="last">
    /// The inclusive upper bound, at least <paramref name="first"/>.
    /// </param>
    public ReservedReasonAttribute(int first, int last)
    {
        First = first;
        Last = last;
    }
}
