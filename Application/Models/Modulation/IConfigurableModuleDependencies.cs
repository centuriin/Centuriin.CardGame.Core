namespace Centuriin.CardGame.Core.Application.Models.Modulation;

/// <summary>
/// Declares ordinary scoped dependencies of a match module.
/// </summary>
public interface IConfigurableModuleDependencies
{
    /// <summary>
    /// Registers a dependency by its concrete type.
    /// </summary>
    /// <typeparam name="TImplementation">
    /// The dependency type.
    /// </typeparam>
    /// <returns>
    /// This dependency builder.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The dependency type implements the entity initializer contract.
    /// </exception>
    public IConfigurableModuleDependencies Add<TImplementation>()
        where TImplementation : class;

    /// <summary>
    /// Registers an implementation for a dependency contract.
    /// </summary>
    /// <typeparam name="TService">
    /// The dependency contract.
    /// </typeparam>
    /// <typeparam name="TImplementation">
    /// The implementation type.
    /// </typeparam>
    /// <returns>
    /// This dependency builder.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The implementation type implements the entity initializer contract.
    /// </exception>
    public IConfigurableModuleDependencies Add<TService, TImplementation>()
        where TService : class
        where TImplementation : class, TService;
}
