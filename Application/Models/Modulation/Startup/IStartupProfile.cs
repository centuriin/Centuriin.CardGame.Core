using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Application.Models.Modulation.Startup;

/// <summary>
/// Supplies startup templates and player decks.
/// </summary>
public interface IStartupProfile
{
    /// <summary>
    /// Enumerates the entity templates supplied by the module.
    /// </summary>
    /// <returns>
    /// The templates available for this match type.
    /// </returns>
    public IEnumerable<TemplateBase> GetTemplates();

    /// <summary>
    /// Enumerates the initial player decks supplied by the module.
    /// </summary>
    /// <returns>
    /// The initial card templates grouped by player identifier.
    /// </returns>
    public IEnumerable<KeyValuePair<PlayerId, IEnumerable<CardTemplate>>> GetPlayerDecks();
}
