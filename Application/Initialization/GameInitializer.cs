using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Initialization;

/// <summary>
/// Builds initial state from the module's entity initializers or an existing snapshot.
/// </summary>
public sealed class GameInitializer : IGameInitializer
{
    private readonly IModulable<IEntityInitializer> _modulable;
    private readonly IEntityIdProvider _entityIds;

    /// <summary>
    /// Initializes a new <see cref="GameInitializer"/> instance.
    /// </summary>
    /// <param name="modulable">
    /// The accessor used to resolve the module's entity initializers in execution order.
    /// </param>
    /// <param name="entityIds">
    /// The allocator shared with the module's entity factories in the initialization scope.
    /// </param>
    public GameInitializer(
        IModulable<IEntityInitializer> modulable, 
        IEntityIdProvider entityIds)
    {
        ArgumentNullException.ThrowIfNull(modulable);
        _modulable = modulable;

        ArgumentNullException.ThrowIfNull(entityIds);
        _entityIds = entityIds;
    }

    /// <inheritdoc/>
    public async Task<IInitialStateContext> InitializeAsync(
        GameDescription description,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);

        token.ThrowIfCancellationRequested();

        var context = new InitialStateContext()
        {
            GameId = description.GameId,
            LastEntityId = _entityIds.LastEntityId,
        };

        var entityInitializers = await _modulable.ResolveCollectionAsync(
            description.GameTypeId,
            token);

        foreach (var initializer in entityInitializers)
        {
            context.Entities.Add(
                await initializer.InitializeAsync(description, context, token));

            context.LastEntityId = _entityIds.LastEntityId;
        }

        return context;
    }

    /// <inheritdoc/>
    public async Task<IInitialStateContext> InitializeAsync(
        IGameSnapshot snapshot,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        token.ThrowIfCancellationRequested();

        return new InitialStateContext()
        {
            GameId = snapshot.GameId,
            LastEntityId = snapshot.LastEntityId,
            Entities = new EntitiesCollection(
                snapshot.Entities.Select(entity => entity.Copy()))
        };
    }

    private sealed class InitialStateContext : IInitialStateContext
    {
        public required GameId GameId { get; init; }

        public EntityId LastEntityId { get; set; }

        public IEntitiesCollection Entities { get; init; } = new EntitiesCollection();
    }
}
