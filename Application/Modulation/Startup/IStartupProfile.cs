using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public interface IStartupProfile
{
    /// <summary>
    /// Enumerate match templates.
    /// </summary>
    public IEnumerable<TemplateBase> GetTemplates();

    /// <summary>
    /// Enumerate player decks
    /// </summary>
    public IEnumerable<KeyValuePair<PlayerId, IEnumerable<CardTemplate>>> GetPlayerDecks();
}
