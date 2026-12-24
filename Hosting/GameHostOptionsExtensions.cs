using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;
using Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

namespace Centuriin.CardGame.Core.Hosting;

/// <summary>
/// Configures storage for authoritative game hosts.
/// </summary>
public static class GameHostOptionsExtensions
{
    /// <summary>
    /// Uses in-memory repositories for authoritative matches.
    /// </summary>
    /// <param name="builder">
    /// The master options builder.
    /// </param>
    /// <returns>
    /// The master options builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> is <see langword="null"/>.
    /// </exception>
    public static GameMasterOptionsBuilder UseInMemoryStorage(this GameMasterOptionsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.UseInMemoryStorage();

        return builder;
    }
}
