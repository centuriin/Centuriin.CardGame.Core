using System.Collections;

namespace Centuriin.CardGame.Core.Engine.ECS.Components;

/// <summary>
/// Stores one component per concrete component type.
/// </summary>
public sealed class ComponentsCollection : IEnumerable<ComponentBase>
{
    private readonly Dictionary<Type, ComponentBase> _components = [];

    /// <summary>
    /// Gets a value indicating whether the collection is empty.
    /// </summary>
    public bool IsEmpty => _components.Count == 0;

    /// <summary>
    /// Creates an empty component collection.
    /// </summary>
    public ComponentsCollection() { }

    /// <summary>
    /// Creates a collection of the supplied components.
    /// </summary>
    /// <param name="components">
    /// The initial components.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="components"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Multiple components have the same concrete type.
    /// </exception>
    public ComponentsCollection(
        IEnumerable<ComponentBase> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        _components = components.ToDictionary(k => k.GetType());
    }

    /// <summary>
    /// Adds or replaces components by concrete type.
    /// </summary>
    /// <param name="components">
    /// The components to add or replace.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="components"/> is <see langword="null"/>.
    /// </exception>
    public void Set(params IEnumerable<ComponentBase> components)
    {
        ArgumentNullException.ThrowIfNull(components);

        foreach (var component in components)
        {
            _components[component.GetType()] = component;
        }
    }

    /// <summary>
    /// Retrieves the component of the requested concrete type.
    /// </summary>
    /// <typeparam name="T">
    /// Concrete component type.
    /// </typeparam>
    /// <returns>
    /// Component of <typeparamref name="T"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The requested component is not present.
    /// </exception>
    public T Get<T>() where T : ComponentBase
    {
        if (!_components.TryGetValue(typeof(T), out var component))
            throw new InvalidOperationException(
                $"Component {typeof(T).Name} not found.");

        return (T)component;
    }

    /// <summary>
    /// Checks for a component by concrete type.
    /// </summary>
    /// <typeparam name="T">
    /// Concrete type of component.
    /// </typeparam>
    /// <returns>
    /// <see langword="true"/> when the component exists; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool Has<T>() where T : ComponentBase =>
        _components.ContainsKey(typeof(T));

    /// <summary>
    /// Removes the component of the requested concrete type, when present.
    /// </summary>
    /// <typeparam name="T">
    /// Concrete type.
    /// </typeparam>
    public void Remove<T>() where T : ComponentBase
        => _components.Remove(typeof(T));

    /// <inheritdoc/>
    public IEnumerator<ComponentBase> GetEnumerator() =>
        _components.Values.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
