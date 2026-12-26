using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic.Profiles.Pipeline;

/// <summary>
/// Creates configured match systems and registers their event subscriptions.
/// </summary>
public sealed class GamePipelineLoader : IMatchLoader
{
    private readonly IConsumingSubscriberDispatcher _consumingDispatcher;
    private readonly IProducingSubscriberDispatcher _producingDispatcher;
    private readonly ISystemFactory _systemFactory;
    private readonly ConfigurableGamePipeline _configurableGamePipeline = new();

    /// <summary>
    /// Creates a <see cref="GamePipelineLoader"/>.
    /// </summary>
    /// <param name="consumingDispatcher">
    /// The dispatcher used to invoke state-changing subscribers.
    /// </param>
    /// <param name="producingDispatcher">
    /// The dispatcher used to invoke event-producing subscribers.
    /// </param>
    /// <param name="systemFactory">
    /// The factory for configured systems.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="consumingDispatcher"/>, <paramref name="producingDispatcher"/>,
    /// or <paramref name="systemFactory"/> is <see langword="null"/>.
    /// </exception>
    public GamePipelineLoader(
        IConsumingSubscriberDispatcher consumingDispatcher,
        IProducingSubscriberDispatcher producingDispatcher,
        ISystemFactory systemFactory)
    {
        ArgumentNullException.ThrowIfNull(consumingDispatcher);
        _consumingDispatcher = consumingDispatcher;

        ArgumentNullException.ThrowIfNull(producingDispatcher);
        _producingDispatcher = producingDispatcher;

        ArgumentNullException.ThrowIfNull(systemFactory);
        _systemFactory = systemFactory;
    }

    /// <inheritdoc/>
    public void Load(IMatch match, MatchLoadingContext context)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(context);

        context.Profile.Configure(_configurableGamePipeline);

        var configurableSystems = _configurableGamePipeline.Freeze();

        foreach (var configurableSystem in configurableSystems)
        {
            var system = configurableSystem.Create.Invoke(_systemFactory);

            foreach (var subscription in configurableSystem.ConsumingSubscriptions)
            {
                subscription.Invoke(_consumingDispatcher, system);
            }

            foreach (var subscription in configurableSystem.ProducingSubscriptions)
            {
                subscription.Invoke(_producingDispatcher, system);
            }
        }
    }
}
