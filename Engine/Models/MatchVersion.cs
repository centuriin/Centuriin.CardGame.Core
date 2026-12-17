namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Identifies the event-batch version of a match.
/// </summary>
public readonly record struct MatchVersion : IComparable<MatchVersion>
{
    /// <summary>
    /// Gets the version before any event batches have been executed.
    /// </summary>
    public static MatchVersion Default { get; } = new(0);

    /// <summary>
    /// Gets the underlying numeric value.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// Creates a <see cref="MatchVersion"/>.
    /// </summary>
    /// <param name="value">
    /// The non-negative numeric version.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="value"/> is negative.
    /// </exception>
    public MatchVersion(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    /// <inheritdoc/>
    public int CompareTo(MatchVersion other) => Value.CompareTo(other.Value);

    public static implicit operator int(MatchVersion version) => version.Value;

    public static implicit operator MatchVersion(int version) => new(version);

    /// <summary>
    /// Returns the next sequential value.
    /// </summary>
    /// <param name="version">
    /// The match version to advance.
    /// </param>
    /// <returns>
    /// The next version.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="version"/> is at the maximum numeric version.
    /// </exception>
    public static MatchVersion operator ++(MatchVersion version) =>
        new(version.Value + 1);

    public static MatchVersion operator +(MatchVersion first, MatchVersion second) =>
        new(first.Value + second.Value);

    public static MatchVersion operator -(MatchVersion first, MatchVersion second) =>
        new(first.Value - second.Value);

    /// <summary>
    /// Compares versions.
    /// </summary>
    /// <param name="first">
    /// The left operand.
    /// </param>
    /// <param name="second">
    /// The right operand.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the first version is greater.
    /// </returns>
    public static bool operator >(MatchVersion first, MatchVersion second) =>
        first.Value > second.Value;

    /// <summary>
    /// Compares versions.
    /// </summary>
    /// <param name="first">
    /// The left operand.
    /// </param>
    /// <param name="second">
    /// The right operand.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the left version is greater than or equal to the right.
    /// </returns>
    public static bool operator >=(MatchVersion first, MatchVersion second) =>
        first.Value >= second.Value;

    /// <summary>
    /// Compares versions.
    /// </summary>
    /// <param name="first">
    /// The left operand.
    /// </param>
    /// <param name="second">
    /// The right operand.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the first version is lower.
    /// </returns>
    public static bool operator <(MatchVersion first, MatchVersion second) =>
        first.Value < second.Value;

    /// <summary>
    /// Compares versions.
    /// </summary>
    /// <param name="first">
    /// The left operand.
    /// </param>
    /// <param name="second">
    /// The right operand.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the left version is less than or equal to the right.
    /// </returns>
    public static bool operator <=(MatchVersion first, MatchVersion second) =>
        first.Value <= second.Value;
}
