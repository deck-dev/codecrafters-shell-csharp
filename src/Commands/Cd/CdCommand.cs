// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Cd;

/// <summary>
/// Executes the 'cd' (change directory) command, which changes the current working directory.
/// </summary>
/// <remarks>
/// This command changes the shell's current working directory to the specified path.
/// It handles both absolute and relative paths and provides appropriate error messages
/// when the directory does not exist or cannot be accessed.
/// </remarks>
public sealed class CdCommand :  ICommand<CdRequest>
{
    /// <summary>
    /// Executes the cd command asynchronously to change the current working directory.
    /// </summary>
    /// <param name="request">The request object containing the target directory path.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>A completed task representing the asynchronous operation.</returns>
    /// <exception cref="DirectoryNotFoundException">
    /// Caught internally when the specified directory does not exist. 
    /// Outputs an error message: "cd: no such file or directory: {path}"
    /// </exception>
    /// <exception cref="Exception">
    /// Caught internally for any other errors during directory change.
    /// Outputs an error message: "cd: error changing directory: {message}"
    /// </exception>
    /// <remarks>
    /// The method uses <see cref="Directory.SetCurrentDirectory"/> to change the working directory.
    /// All exceptions are handled internally and error messages are written to the console.
    /// The method always completes successfully without throwing exceptions.
    /// </remarks>
    public Task ExecuteAsync(CdRequest request, CancellationToken token)
    {
        try
        {
            // Replace ~ with the user's home directory if present in the path
            if(request.Path.Contains('~'))
            {
                string homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                request = new CdRequest(Path: request.Path.Replace("~", homeDirectory));
            }
            
            Directory.SetCurrentDirectory(request.Path);
        }
        catch (DirectoryNotFoundException)
        {
            Console.WriteLine($"cd: no such file or directory: {request.Path}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"cd: error changing directory: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}