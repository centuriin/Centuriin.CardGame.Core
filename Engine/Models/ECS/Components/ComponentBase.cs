namespace Centuriin.CardGame.Core.Engine.Models.ECS.Components;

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
    /// Copy mutable state in the copy constructor or override this method.
    /// </remarks>
    public virtual ComponentBase Copy() => this with { };
}