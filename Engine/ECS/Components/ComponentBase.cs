namespace Centuriin.CardGame.Core.Engine.ECS.Components;

/// <summary>
/// Base class for components.
/// </summary>
public abstract record class ComponentBase
{
    /// <summary>
    /// Creates a copy of the concrete component using the record copy constructor.
    /// </summary>
    /// <remarks>
    /// Components with mutable reference values should copy those values in their
    /// record copy constructor or override this method to return an independent copy.
    /// </remarks>
    public virtual ComponentBase Copy() => this with { };
}