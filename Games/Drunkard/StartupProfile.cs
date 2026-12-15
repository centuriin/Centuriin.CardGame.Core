using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Supplies Drunkard's templates and initial shared deck.
/// </summary>
internal sealed class StartupProfile : IStartupProfile
{
    /// <inheritdoc/>
    public IEnumerable<TemplateBase> GetTemplates() => TemplatesRegistry.GetTemplates();

    /// <inheritdoc/>
    public IEnumerable<KeyValuePair<PlayerId, IEnumerable<CardTemplate>>> GetPlayerDecks()
    {
        yield return new KeyValuePair<PlayerId, IEnumerable<CardTemplate>>(
            PlayerId.System,
            TemplatesRegistry.GetCardTemplates());
    }
}
