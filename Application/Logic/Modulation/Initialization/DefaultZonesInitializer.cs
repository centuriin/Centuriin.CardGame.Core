using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;

/// <summary>
/// Creates zones and assigns owners to hands, decks, and per-player slots.
/// </summary>
public sealed class DefaultZonesInitializer : IEntityInitializer
{
    private readonly ITemplatesRepository _templatesRepository;
    private readonly IEntityFactory<Zone, ZoneTemplate> _factory;

    /// <summary>
    /// Creates a <see cref="DefaultZonesInitializer"/>.
    /// </summary>
    /// <param name="templatesRepository">
    /// The zone template repository.
    /// </param>
    /// <param name="factory">
    /// The zone factory.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="templatesRepository"/> or <paramref name="factory"/> is
    /// <see langword="null"/>.
    /// </exception>
    public DefaultZonesInitializer(
        ITemplatesRepository templatesRepository,
        IEntityFactory<Zone, ZoneTemplate> factory)
    {
        ArgumentNullException.ThrowIfNull(templatesRepository);
        _templatesRepository = templatesRepository;

        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(context);

        token.ThrowIfCancellationRequested();

        var zoneTemplates = await _templatesRepository.GetTemplatesAsync<ZoneTemplate>(
            description.GameTypeId,
            token);

        var activePlayersCount = description.PlayerIds
            .Count(x => x != PlayerId.System);

        var templates = zoneTemplates
            .Select(x =>
                (x.Scope) switch
                {
                    ZoneScope.PerPlayer => Enumerable.Repeat(x, activePlayersCount),
                    _ => [x]
                })
            .SelectMany(x => x)
            .ToList();

        var zones = _factory.Create(templates);

        AddLinksBetweenPlayersAndZones(
            context,
            zones,
            PlayerRole.Participant,
            ZoneRole.Hand);

        AddLinksBetweenPlayersAndZones(
            context,
            zones,
            PlayerRole.Bank,
            ZoneRole.Deck);

        var playerSlots = zoneTemplates
            .Where(template =>
                template.Scope == ZoneScope.PerPlayer
                && template.Components
                    .OfType<ZoneRoleComponent>()
                    .Any(x => x.Role == ZoneRole.Slot));

        foreach (var template in playerSlots)
        {
            AddLinksBetweenPlayersAndZones(
                context,
                zones.WithComponent((TemplateComponent x) => x.TemplateId == template.Id),
                PlayerRole.Participant,
                ZoneRole.Slot);
        }

        return [.. zones.Select(x => x.Entity)];
    }

    private static void AddLinksBetweenPlayersAndZones(
        IReadOnlyInitialStateContext context,
        IEnumerable<EditableEntity<Zone>> zones,
        PlayerRole playerRole,
        ZoneRole zoneRole)
    {
        var suitablePlayers = context.Entities
            .Query<Player>()
            .WithComponent((PlayerRoleComponent x) => x.Role.HasFlag(playerRole));

        var suitableZones = zones
            .WithComponent((ZoneRoleComponent x) => x.Role == zoneRole);

        foreach (var (zone, player) in suitableZones.Zip(suitablePlayers))
        {
            var ownerId = player.Id;

            zone.Set(new OwnerComponent(ownerId));
        }
    }
}
