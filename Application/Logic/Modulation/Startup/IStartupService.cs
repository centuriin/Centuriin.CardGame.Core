using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

/// <summary>
/// Initializes one kind of data for a registered match type.
/// </summary>
public interface IStartupService
{
    /// <summary>
    /// Initializes the service's data from the startup profile.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="profile">
    /// The source of the match type's startup data.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="profile"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task StartupAsync(
        GameTypeId gameTypeId,
        IStartupProfile profile,
        CancellationToken token);
}