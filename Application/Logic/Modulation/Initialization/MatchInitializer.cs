using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;

/// <summary>
/// Runs the module's entity initializers in order.
/// </summary>
public sealed class MatchInitializer : IMatchInitializer
{
    private readonly IModulable<IEntityInitializer> _modulable;
    private readonly IEntityIdProvider _entityIds;

    /// <summary>
    /// Creates a <see cref="MatchInitializer"/>.
    /// </summary>
    /// <param name="modulable">
    /// Resolves the module's entity initializers in execution order.
    /// </param>
    /// <param name="entityIds">
    /// The identifier allocator shared with the module's entity factories.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="modulable"/> or <paramref name="entityIds"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchInitializer(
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
        MatchDescription description,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);

        token.ThrowIfCancellationRequested();

        var context = new InitialStateContext()
        {
            MatchId = description.MatchId,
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

    private sealed class InitialStateContext : IInitialStateContext
    {
        public required MatchId MatchId { get; init; }

        public EntityId LastEntityId { get; set; }

        public IEntitiesCollection Entities { get; init; } = new EntitiesCollection();
    }
}
