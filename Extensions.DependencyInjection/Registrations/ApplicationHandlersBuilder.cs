using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models.Events;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Configures ordered application event subscriptions for a host.
/// </summary>
/// <remarks>
/// The dispatcher resolves these subscriptions as scoped handlers for each publication.
/// Direct registrations of <see cref="IApplicationHandler{TEvent}"/> remain available
/// through dependency injection independently of the dispatcher's subscriptions.
/// </remarks>
public sealed class ApplicationHandlersBuilder
{
    private readonly List<Subscription> _subscriptions = new();
    private Action Verify { get; }

    internal ApplicationHandlersBuilder(Action verify)
    {
        ArgumentNullException.ThrowIfNull(verify);
        Verify = verify;
    }

    /// <summary>
    /// Subscribes a handler to every concrete match event declared by its handler contracts.
    /// </summary>
    /// <typeparam name="THandler">
    /// The concrete handler implementation.
    /// </typeparam>
    /// <returns>
    /// This subscription builder.
    /// </returns>
    /// <remarks>
    /// All selected subscriptions are added together after validation.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The configuration is complete, the handler is abstract or has no concrete match
    /// event contracts, or any of the subscriptions already exists.
    /// </exception>
    public ApplicationHandlersBuilder Add<THandler>()
        where THandler : class
    {
        Verify();

        return Add(typeof(THandler), GetEventTypes(typeof(THandler)));
    }

    /// <summary>
    /// Subscribes a handler to the selected match event.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The concrete match event.
    /// </typeparam>
    /// <typeparam name="THandler">
    /// The concrete handler implementation.
    /// </typeparam>
    /// <returns>
    /// This subscription builder.
    /// </returns>
    /// <remarks>
    /// A handler for a base event type can subscribe to a concrete event it accepts.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The configuration is complete, the event or handler is abstract, or the
    /// subscription already exists.
    /// </exception>
    public ApplicationHandlersBuilder Add<TEvent, THandler>()
        where TEvent : IMatchApplicationEvent
        where THandler : class, IApplicationHandler<TEvent>
    {
        Verify();
        ValidateEventType(typeof(TEvent));

        return Add(typeof(THandler), [typeof(TEvent)]);
    }

    /// <summary>
    /// Replaces all subscriptions of a handler in their original positions.
    /// </summary>
    /// <typeparam name="TOld">
    /// The handler whose subscriptions to replace.
    /// </typeparam>
    /// <typeparam name="TNew">
    /// The concrete handler implementation for all selected events.
    /// </typeparam>
    /// <returns>
    /// This subscription builder.
    /// </returns>
    /// <remarks>
    /// All selected subscriptions are replaced together after validation.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The configuration is complete, the selection is empty or includes a replaced
    /// subscription, or a replacement is incompatible or duplicates a subscription.
    /// </exception>
    public ApplicationHandlersBuilder Replace<TOld, TNew>()
        where TOld : class
        where TNew : class
    {
        Verify();

        return Replace(typeof(TOld), typeof(TNew), eventType: null);
    }

    /// <summary>
    /// Replaces a handler for the selected match event in its original position.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The concrete match event.
    /// </typeparam>
    /// <typeparam name="TOld">
    /// The handler whose subscription to replace.
    /// </typeparam>
    /// <typeparam name="TNew">
    /// The concrete replacement handler implementation.
    /// </typeparam>
    /// <returns>
    /// This subscription builder.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The configuration is complete, the event or replacement is abstract, the target
    /// is absent or has already been replaced, or the replacement duplicates a subscription.
    /// </exception>
    public ApplicationHandlersBuilder Replace<TEvent, TOld, TNew>()
        where TEvent : IMatchApplicationEvent
        where TOld : class, IApplicationHandler<TEvent>
        where TNew : class, IApplicationHandler<TEvent>
    {
        Verify();
        ValidateEventType(typeof(TEvent));

        return Replace(typeof(TOld), typeof(TNew), typeof(TEvent));
    }

    internal void Register(IServiceCollection services)
    {
        foreach (var subscription in _subscriptions)
        {
            services.AddKeyedScoped(
                GetHandlerContract(subscription.EventType),
                ServiceKeys.APPLICATION_SUBSCRIPTIONS,
                subscription.HandlerType);
        }

        services.AddSingleton<
            IApplicationDispatcher<IMatchApplicationEvent>,
            ApplicationDispatcher<IMatchApplicationEvent>>();
    }

    private ApplicationHandlersBuilder Add(Type handlerType, IReadOnlyList<Type> eventTypes)
    {
        if (eventTypes.Count == 0)
        {
            throw new InvalidOperationException($"Handler '{handlerType}' has no concrete match event contracts.");
        }

        if (handlerType.IsAbstract)
        {
            throw new InvalidOperationException(
                $"Handler '{handlerType}' for events '{string.Join(", ", eventTypes)}' is abstract.");
        }

        foreach (var eventType in eventTypes)
        {
            if (IsSubscribed(eventType, handlerType))
            {
                throw new InvalidOperationException(
                    $"Handler '{handlerType}' is already subscribed to event '{eventType}'.");
            }
        }

        foreach (var eventType in eventTypes)
        {
            _subscriptions.Add(new(eventType, handlerType));
        }

        return this;
    }

    private ApplicationHandlersBuilder Replace(Type oldHandlerType, Type newHandlerType, Type? eventType)
    {
        var targets = _subscriptions
            .Select((subscription, index) => (Subscription: subscription, Index: index))
            .Where(target =>
                (eventType is null || target.Subscription.EventType == eventType)
                && (target.Subscription.OriginalHandlerType == oldHandlerType
                    || target.Subscription.HandlerType == oldHandlerType))
            .ToArray();

        if (targets.Length == 0)
        {
            var events = eventType?.ToString()
                ?? string.Join(
                    ", ",
                    GetEventTypes(oldHandlerType)
                        .Select(type => type.ToString())
                        .DefaultIfEmpty("concrete match events"));

            throw new InvalidOperationException(
                $"Cannot replace handler '{oldHandlerType}' with '{newHandlerType}' for '{events}': "
                + "no matching subscription.");
        }

        foreach (var (subscription, _) in targets)
        {
            var targetEvent = subscription.EventType;

            if (subscription.OriginalHandlerType != subscription.HandlerType)
            {
                throw new InvalidOperationException(
                    $"Cannot replace handler '{oldHandlerType}' with '{newHandlerType}' for event '{targetEvent}': "
                    + $"the subscription for '{subscription.OriginalHandlerType}' was already replaced "
                    + $"with '{subscription.HandlerType}'.");
            }

            if (newHandlerType.IsAbstract || !GetHandlerContract(targetEvent).IsAssignableFrom(newHandlerType))
            {
                throw new InvalidOperationException(
                    $"Cannot replace handler '{oldHandlerType}' for event '{targetEvent}': "
                    + $"'{newHandlerType}' must be a concrete handler for that event.");
            }

            if (IsSubscribed(targetEvent, newHandlerType))
            {
                throw new InvalidOperationException(
                    $"Cannot replace handler '{oldHandlerType}' for event '{targetEvent}': "
                    + $"'{newHandlerType}' is already subscribed.");
            }
        }

        foreach (var (subscription, index) in targets)
        {
            _subscriptions[index] = subscription with { HandlerType = newHandlerType };
        }

        return this;
    }

    private bool IsSubscribed(Type eventType, Type handlerType) =>
        _subscriptions.Any(subscription => subscription.EventType == eventType && subscription.HandlerType == handlerType);

    private static Type[] GetEventTypes(Type handlerType) =>
        handlerType.GetInterfaces()
            .Where(contract =>
                contract.IsGenericType
                && contract.GetGenericTypeDefinition() == typeof(IApplicationHandler<>))
            .Select(contract => contract.GenericTypeArguments[0])
            .Where(IsConcreteMatchEvent)
            .ToArray();

    private static Type GetHandlerContract(Type eventType) => typeof(IApplicationHandler<>).MakeGenericType(eventType);

    private static void ValidateEventType(Type eventType)
    {
        if (!IsConcreteMatchEvent(eventType))
        {
            throw new InvalidOperationException($"'{eventType}' must be a concrete match event.");
        }
    }

    private static bool IsConcreteMatchEvent(Type eventType) =>
        !eventType.IsAbstract && typeof(IMatchApplicationEvent).IsAssignableFrom(eventType);

    private sealed record Subscription(Type EventType, Type HandlerType)
    {
        public Type OriginalHandlerType { get; } = HandlerType;
    }
}
