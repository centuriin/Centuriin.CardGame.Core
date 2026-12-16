namespace Centuriin.CardGame.Core.Engine.Models.Commands;

/// <summary>
/// Defines the inclusive range of reason codes owned by a class.
/// </summary>
/// <remarks>
/// The class may declare and reserve codes in this range. Derived classes cannot.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ReasonRangeAttribute : Attribute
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
    /// Assigns a range of reason codes to the decorated class.
    /// </summary>
    /// <param name="first">The inclusive lower bound.</param>
    /// <param name="last">
    /// The inclusive upper bound, at least <paramref name="first"/>.
    /// </param>
    public ReasonRangeAttribute(int first, int last)
    {
        First = first;
        Last = last;
    }
}
