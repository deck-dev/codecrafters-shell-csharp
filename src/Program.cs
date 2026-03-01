using Codecrafters.Shell.Commands.Abstractions;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Codecrafters.Shell;

internal static class Program
{
    private static async Task Main()
    {
        using var cts = new CancellationTokenSource();

        var hostBuilder = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureServices(services =>
            {
                services.AddSingleton<FileStrategyFactory>();
                services.AddSingleton<CommandRepository>();
                services.AddHostedService<CommandHandlerService>();
                services.RegisterCommands(typeof(Program).Assembly);
            });
        var host = hostBuilder.Build();
        await host.RunAsync(cts.Token).ConfigureAwait(false);
    }
}