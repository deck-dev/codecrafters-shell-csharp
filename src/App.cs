using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

/// <summary>
///     Background service that drives the shell REPL loop:
///     prompt → read → lex → parse → execute pipeline → repeat.
/// </summary>
public sealed class App(
    CommandHistory commandHistory,
    PromptInputReader promptInputReader,
    PipelineExecutor pipelineExecutor) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        commandHistory.LoadHistory();
        
        while (!token.IsCancellationRequested)
            try
            {
                Console.Write("$ ");
                string input = await promptInputReader.ReadAsync(token);

                var tokens = new PromptLexer().Tokenize(input).ToList();
                var prompt = new PromptParser().Parse(tokens);

                bool shouldExit = await pipelineExecutor.ExecuteAsync(prompt, token);
                if (!shouldExit)
                    continue;
                
                commandHistory.SaveHistory();
                return;
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Command execution cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error executing command: {ex.Message}");
            }
    }
}