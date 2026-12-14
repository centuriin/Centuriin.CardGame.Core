using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestRandomProvider : IRandomProvider
{
    private readonly Dictionary<EntityId, int> _positions;

    public TestRandomProvider(IEnumerable<EntityId> shuffleOrder)
    {
        _positions = shuffleOrder
            .Select((id, position) => (id, position))
            .ToDictionary(item => item.id, item => item.position);
    }

    public T Pick<T>(IReadOnlyList<T> list) => list[0];

    public IEnumerable<T> Shuffle<T>(IEnumerable<T> enumerable) => enumerable
        .OrderBy(
            item => item is EntityId id
                ? _positions[id]
                : throw new InvalidOperationException("The fixed shuffle order is defined for entity identifiers."));
}
