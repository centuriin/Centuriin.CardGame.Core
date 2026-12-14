namespace Centuriin.CardGame.Core.Application.Initialization;

/// <summary>
/// Registers a module's entity initializers in execution order.
/// </summary>
public interface IConfigurableEntityInitializers
{
    /// <summary>
    /// Appends a scoped entity initializer associated with the module.
    /// </summary>
    /// <typeparam name="TInitializer">
    /// The entity initializer type.
    /// </typeparam>
    /// <returns>
    /// This initializer builder.
    /// </returns>
    public IConfigurableEntityInitializers Add<TInitializer>()
        where TInitializer : class, IEntityInitializer;
}
