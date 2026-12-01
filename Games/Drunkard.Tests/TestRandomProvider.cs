using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestRandomProvider : IRandomProvider
{
    private readonly Random _random;

    private TestRandomProvider(Random random)
    {
        _random = random;
    }

    public static TestRandomProvider Create() => new(new(0));

    public T Pick<T>(IReadOnlyList<T> list) => list[_random.Next(0, list.Count)];

    public IEnumerable<T> Shuffle<T>(IEnumerable<T> enumerable)
    {
        var materialized = enumerable.ToArray();

        _random.Shuffle(materialized);

        return materialized;
    }
}
