namespace Centuriin.CardGame.Core.Engine.ECS.Components;

/// <summary>
/// Base class for components.
/// </summary>
public abstract record class ComponentBase
{
    /// <summary>
    /// Copies the component using its record copy constructor.
    /// </summary>
    /// <returns>
    /// A copy of the concrete component.
    /// </returns>
    /// <remarks>
    /// Copy mutable references in the record copy constructor or override this method.
    /// </remarks>
    public virtual ComponentBase Copy() => this with { };
}