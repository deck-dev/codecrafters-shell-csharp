// File documentation: part of the Codecrafters.Shell implementation.

namespace Codecrafters.Shell.Services;

/// <summary>
///     A factory class responsible for creating platform-specific file strategy implementations.
/// </summary>
/// <remarks>
///     This factory uses the Factory design pattern to encapsulate the creation logic for different
///     <see cref="IFileValidator" /> implementations based on the current operating system platform.
///     It supports Windows and Unix-like platforms (Linux, macOS) and throws exceptions for unsupported platforms.
/// </remarks>
public sealed class FileValidatorFactory
{
    /// <summary>
    ///     Creates an appropriate <see cref="IFileValidator" /> implementation based on the specified platform.
    /// </summary>
    /// <param name="id">The platform identifier indicating the operating system type.</param>
    /// <returns>
    ///     A platform-specific implementation of <see cref="IFileValidator" />:
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <see cref="WindowsFileValidator" /> for Windows platforms (Win32S, Win32Windows, Win32NT,
    ///                 WinCE)
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description><see cref="UnixFileValidator" /> for Unix-like platforms (Unix, macOSX)</description>
    ///         </item>
    ///     </list>
    /// </returns>
    /// <exception cref="NotImplementedException">Thrown when the platform is Xbox or Other.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the platform ID is not recognized or supported.</exception>
    public IFileValidator Create(PlatformID id)
    {
        return id switch
        {
            PlatformID.Win32S or PlatformID.Win32Windows or PlatformID.Win32NT or PlatformID.WinCE =>
                new WindowsFileValidator(),
            PlatformID.Unix or PlatformID.MacOSX => new UnixFileValidator(),
            PlatformID.Xbox or PlatformID.Other => throw new ArgumentException($"'{id}' not supported.", nameof(id)),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };
    }
}