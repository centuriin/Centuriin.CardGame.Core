using Centuriin.CardGame.Core.Engine.Loading.Configuration.Commands;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;

namespace Centuriin.CardGame.Core.Engine.Loading.Configuration;

/// <summary>
/// Defines a match module key, event pipeline, and command validation configuration.
/// </summary>
public interface IGameProfile
{
    /// <summary>
    /// Configures the match's systems and their selected event subscriptions.
    /// </summary>
    /// <param name="configurableGamePipeline">
    /// The builder used to configure match systems and event subscriptions.
    /// </param>
    public void Configure(IConfigurableGamePipeline configurableGamePipeline);

    /// <summary>
    /// Configures the validation rules for commands supported by the match.
    /// </summary>
    /// <param name="configurableCommandValidations">
    /// The builder used to configure command validation rules.
    /// </param>
    public void Configure(IConfigurableCommandValidator configurableCommandValidations);
}
