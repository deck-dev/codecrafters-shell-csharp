// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Extensions;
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
                services.AddSingleton<FileValidatorFactory>();
                services.AddSingleton<Lcp>();
                services.AddSingleton<FileSystemFetcher>();
                services.AddSingleton<BuiltInCommandFetcher>();
                services.AddSingleton<ExternalCommandFetcher>();
                services.AddSingleton<PromptInputReader>();
                services.AddHostedService<PromptService>();
                services.RegisterCommands(typeof(Program).Assembly);
            });
        var host = hostBuilder.Build();
        await host.RunAsync(cts.Token).ConfigureAwait(false);
    }
}