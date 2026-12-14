using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

namespace Centuriin.CardGame.Core.Engine.Logic.Profiles;

/// <summary>
/// Configures standard match systems and active-player validation.
/// </summary>
internal sealed class DefaultProfile : IGameProfile
{
    private DefaultProfile() { }

    /// <summary>
    /// Gets the shared instance.
    /// </summary>
    public static DefaultProfile Instance { get; } = new();

    /// <inheritdoc/>
    public void Configure(IConfigurableGamePipeline configurableGamePipeline)
    {
        ArgumentNullException.ThrowIfNull(configurableGamePipeline);

        _ = configurableGamePipeline
            .Add<DefaultSetupTurnFlowSystem>()
                .ForEvent<MatchStartedEvent>()
                .Pipeline

            .Add<DefaultDealerSystem>()
                .ForEvent<MatchStartedEvent>()
                .Pipeline

            .Add<DefaultTurnFlowSystem>()
                .ForEvent<TurnFlowDefinedEvent>()
                .ForEvent<TurnEndedEvent>()
                .Pipeline

            .Add<DefaultCardMovementSystem>()
                .ForEvent<CardDealtEvent>();
    }
    /// <inheritdoc/>
    public void Configure(IConfigurableCommandValidator configurableCommandValidations)
    {
        ArgumentNullException.ThrowIfNull(configurableCommandValidations);

        configurableCommandValidations
            .AddGeneralRule<ActorIsActivePlayerRule>();
    }
}
