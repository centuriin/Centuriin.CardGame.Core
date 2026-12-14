using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

/// <summary>
/// Indexes templates by match type and concrete template type.
/// </summary>
internal sealed class TemplatesRepository : ITemplatesRepository
{
    private readonly Dictionary<GameTypeId, Dictionary<Type, List<TemplateBase>>> _storage = new();

    /// <inheritdoc/>
    public Task<bool> HasTemplatesAsync(
        GameTypeId gameTypeId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return Task.FromResult(_storage.ContainsKey(gameTypeId));
    }

    /// <inheritdoc/>
    public Task InitTemplatesAsync(
        GameTypeId gameTypeId,
        IEnumerable<TemplateBase> templates,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(templates);

        token.ThrowIfCancellationRequested();

        if (_storage.ContainsKey(gameTypeId))
        {
            throw new InvalidOperationException(
                $"Templates for match type {gameTypeId.Value} already initialized.");
        }

        _storage[gameTypeId] = templates
            .GroupBy(k => k.GetType())
            .ToDictionary(k => k.Key, v => v.ToList());

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyCollection<TTemplate>> GetTemplatesAsync<TTemplate>(
        GameTypeId gameTypeId,
        CancellationToken token)
        where TTemplate : TemplateBase
    {
        if (!_storage.TryGetValue(gameTypeId, out var gameTypeTemplates))
        {
            throw new InvalidOperationException(
                $"Can't find templates for match type {gameTypeId.Value}.");
        }

        var templateType = typeof(TTemplate);
        if (!gameTypeTemplates.TryGetValue(templateType, out var templates))
        {
            throw new InvalidOperationException(
                $"Can't find templates for type {templateType.Name}.");
        }

        return Task.FromResult<IReadOnlyCollection<TTemplate>>(
            [.. templates.Cast<TTemplate>()]);
    }
}
