using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using OpenTelemetry.Trace;

using Serilog;

namespace Centuriin.CardGame.Core.Hosting;

/// <summary>
/// Creates web application builders configured to host card game matches.
/// </summary>
public static class GameHost
{
    /// <summary>
    /// Creates a configured game host builder.
    /// </summary>
    /// <param name="setup">
    /// The callback that configures storage and at least one game module.
    /// </param>
    /// <returns>
    /// The web application builder with the configured host services.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits storage registration or game modules.
    /// </exception>
    public static WebApplicationBuilder CreateBuilder(
        Action<GameHostOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var optionsBuilder = new GameHostOptionsBuilder();

        setup.Invoke(optionsBuilder);

        return CreateWebHostBuilder(optionsBuilder.Build());
    }

    private static WebApplicationBuilder CreateWebHostBuilder(
        GameHostOptions options)
    {
        var builder = WebApplication.CreateBuilder();

        builder.Services
            .AddHostedService<StartupHostedService>()

            .AddObservability(builder.Configuration)
            .AddInfrastructure(options)
            .AddGameCore(options);

        return builder;
    }

    private static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration)
        => services
            .AddOpenTelemetry()
                .WithTracing(x =>
                    x.AddSource(Telemetry.ACTIVITY_SOURCE_NAME)
                     .AddConsoleExporter())
            .Services
            .AddSerilog(x => x.ReadFrom.Configuration(configuration));

    private static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        GameHostOptions options)
        => options
            .UseStorage(services);

    private static IServiceCollection AddGameCore(
        this IServiceCollection services,
        GameHostOptions options) =>
        services
            .AddCardGameEngine()
            .AddCardGameApplication(builder =>
                builder
                    .SetIsMaster(options.IsMaster)
                    .SetModules(options.Modules));
}
