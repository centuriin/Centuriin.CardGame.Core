using System.Collections;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

internal sealed record TestBatch(MatchVersion MatchVersion) : IMatchEventsBatch
{
    public IReadOnlyList<IMatchEvent> Events { get; } = [];

    public IEnumerator<IMatchEvent> GetEnumerator() => Events.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
