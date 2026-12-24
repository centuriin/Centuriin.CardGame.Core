using Centuriin.CardGame.Core.Application.Logic;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Invokes scoped application handlers sequentially.
/// </summary>
/// <typeparam name="TEvent">
/// The handled event type.
/// </typeparam>
internal sealed class ApplicationDispatcher<TEvent> : IApplicationDispatcher<TEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Creates an <see cref="ApplicationDispatcher{TEvent}"/>.
    /// </summary>
    /// <param name="scopeFactory">
    /// The service scope factory.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="scopeFactory"/> is <see langword="null"/>.
    /// </exception>
    public ApplicationDispatcher(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    public async Task PublishAsync<T>(T @event, CancellationToken token)
        where T : TEvent
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        if (@event.GetType() != typeof(T))
        {
            throw new ArgumentException(
                "Need concrete type for event.",
                nameof(@event));
        }

        await using var scope = _scopeFactory.CreateAsyncScope();

        foreach (var handler in scope.ServiceProvider
            .GetKeyedServices<IApplicationHandler<T>>(ServiceKeys.APPLICATION_SUBSCRIPTIONS))
        {
            await handler.HandleAsync(@event, token);
        }
    }
}
