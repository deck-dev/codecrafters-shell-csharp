using Codecrafters.Shell.Extensions;
using Codecrafters.Shell.History;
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
                services.AddSingleton<OutputWriter>();
                services.AddSingleton<LongestCommonPrefixStrategy>();
                services.AddSingleton<FileSystemFetcher>();
                services.AddSingleton<BuiltInCommandFetcher>();
                services.AddSingleton<ExternalCommandFetcher>();
                services.AddSingleton<PromptInputReader>();
                services.AddSingleton<CommandHistory>();
                services.AddTransient<ICommandHistoryPublisher>(sp => sp.GetRequiredService<CommandHistory>());
                services.AddTransient<ICommandHistorySubscriber>(sp => sp.GetRequiredService<CommandHistory>());
                services.RegisterShellCommands(typeof(Program).Assembly);
                services.AddHostedService<App>();
            });
        var host = hostBuilder.Build();
        await host.RunAsync(cts.Token).ConfigureAwait(false);
    }
}