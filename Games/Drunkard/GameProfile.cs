using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Rules;
using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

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
