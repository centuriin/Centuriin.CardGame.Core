using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;

namespace Centuriin.CardGame.Core.Console;

internal sealed class MatchEntityState
{
    private readonly Type _type;
    private readonly EntityId _id;
    private readonly ComponentBase[] _components;

    private MatchEntityState(Type type, EntityId id, ComponentBase[] components)
    {
        _type = type;
        _id = id;
        _components = components;
    }

    public static MatchEntityState Capture(EntityBase entity)
    {
        // These component records hold immutable values and can be shared across entity copies.
        ComponentBase?[] components =
        [
            GetComponent<TemplateComponent>(entity),
            GetComponent<PlayerIdentifierComponent>(entity),
            GetComponent<PlayerRoleComponent>(entity),
            GetComponent<ZoneRoleComponent>(entity),
            GetComponent<HasPrimaryCards>(entity),
            GetComponent<OwnerComponent>(entity),
            GetComponent<ZoneComponent>(entity),
            GetComponent<RankComponent>(entity),
            GetComponent<SuitComponent>(entity),
            GetComponent<PositionComponent>(entity)
        ];

        return new(entity.GetType(), entity.Id, components.OfType<ComponentBase>().ToArray());
    }

    public EntityBase CreateEntity()
    {
        if (_type == typeof(Card))
        {
            return new Card(_id, _components);
        }

        if (_type == typeof(Player))
        {
            return new Player(_id, _components);
        }

        if (_type == typeof(Zone))
        {
            return new Zone(_id, _components);
        }

        throw new InvalidOperationException($"Unsupported match entity type {_type.Name}.");
    }

    public bool HasSameValues(MatchEntityState other) =>
        _type == other._type
        && _id == other._id
        && _components.SequenceEqual(other._components);

    private static T? GetComponent<T>(EntityBase entity) where T : ComponentBase =>
        entity.Has<T>() ? entity.Get<T>() : null;
}
