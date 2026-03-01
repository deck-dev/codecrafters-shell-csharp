using Codecrafters.Shell.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Codecrafters.Shell;

internal static class Program
{
    private static async Task Main()
    {
        var hostBuilder = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureServices(services =>
            {
                services.AddSingleton<CommandRepository>();
                services.AddHostedService<CommandHandlerService>();
            });
        var host = hostBuilder.Build();
        await host.RunAsync();
    }
}