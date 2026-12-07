using Centuriin.CardGame.Core.Application.Modulation.Startup;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

internal sealed class StartupProfile : IStartupProfile
{
    public IEnumerable<TemplateBase> GetTemplates() => TemplatesRegistry.GetTemplates();

    public IEnumerable<KeyValuePair<PlayerId, IEnumerable<CardTemplate>>> GetPlayerDecks()
    {
        yield return new KeyValuePair<PlayerId, IEnumerable<CardTemplate>>(
            PlayerId.System,
            TemplatesRegistry.GetCardTemplates());
    }
}
