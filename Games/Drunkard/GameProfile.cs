using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Validation;
using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Commands.Rules;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Loading.Configuration;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Commands;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;

namespace Centuriin.CardGame.Core.Drunkard;

internal sealed class GameProfile : IGameProfile
{
    /// <inheritdoc/>
    public void Configure(IConfigurableGamePipeline configurableGamePipeline)
    {
        ArgumentNullException.ThrowIfNull(configurableGamePipeline);

        _ = configurableGamePipeline
            .Add<PlayCardSystem>()
                .ForEvent<PlayCardEvent>()
                .ForEvent<CardPlayedEvent>()
                .Pipeline

            .UseDefaultProfile()

            .AddBefore<DefaultTurnFlowSystem, HandRefillSystem>()
                .ForEvent<TurnEndedEvent>()
                .ForEvent<HandRefilledEvent>()
                .Pipeline

            .Replace<DefaultDealerSystem, DealerSystem>()
                .ForEvent<MatchStartedEvent>()
                .ForEvent<CardDealtEvent>()
                .Pipeline

            .Add<BattleSystem>()
                .ForEvent<CardPlayedEvent>()
                .Pipeline

            .Add<DisputeSystem>()
                .ForEvent<BattleDisputedEvent>()
                .Pipeline

            .Add<BattleAwardSystem>()
                .ForEvent<BattleResolvedEvent>()
                .Pipeline

            .Add<VictorySystem>()
                .ForEvent<BattleResolvedEvent>()
                .ForEvent<MatchWonEvent>()
                .ForEvent<MatchDrawnEvent>();
    }

    /// <inheritdoc/>
    public void Configure(IConfigurableCommandValidator configurableCommandValidations)
    {
        ArgumentNullException.ThrowIfNull(configurableCommandValidations);

        _ = configurableCommandValidations
            .AddGeneralRule<ActorIsActivePlayerRule>()
            .AddValidation<PlayCardCommand>()
                .AddRule<PlayCardAvailabilityRule>();
    }
}
