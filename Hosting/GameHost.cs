using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using OpenTelemetry.Trace;

using Serilog;

namespace Centuriin.CardGame.Core.Hosting;

public static class GameHost
{
    public static WebApplicationBuilder CreateBuilder(
        Action<GameHostBuilder> setupBuilder)
    {
        ArgumentNullException.ThrowIfNull(setupBuilder);

        var builder = new GameHostBuilder();

        setupBuilder.Invoke(builder);

        return CreateWebHostBuilder(builder.Build());
    }

    private static WebApplicationBuilder CreateWebHostBuilder(
        GameHostBuilderOptions options)
    {
        var rawBuilder = WebApplication.CreateBuilder();

        rawBuilder.Services
            .AddHostedService<StartupHostedService>()

            .AddObservability(rawBuilder.Configuration)
            .AddInfrastructure(options)
            .AddGameCore(options);

        return rawBuilder;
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
        GameHostBuilderOptions options)
        => options
            .UseStorage(services);

    private static IServiceCollection AddGameCore(
        this IServiceCollection services,
        GameHostBuilderOptions options) =>
        services
            .AddCardGameEngine()
            .AddCardGameApplication(builder =>
                builder
                    .SetIsMaster(options.IsMaster)
                    .SetModules(options.Modules));
}
