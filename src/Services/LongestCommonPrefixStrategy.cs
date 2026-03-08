namespace Codecrafters.Shell.Services;

/// <summary>
///     Computes the Longest Common Prefix (LCP) of a set of strings.
/// </summary>
public sealed class LongestCommonPrefixStrategy
{
    /// <summary>
    ///     Extracts the longest common prefix shared by all provided strings.
    /// </summary>
    /// <param name="args">The strings to compare.</param>
    /// <returns>
    ///     The longest common prefix, the single argument if only one is provided,
    ///     or <c>null</c> if the list is empty or no common prefix exists.
    /// </returns>
    public string? Extract(params string[] args)
    {
        return args.Length switch
        {
            // Empty list, no matches
            0 => null,
            // Just one argument, return it immediately
            1 => args.First(),
            _ => ExtractInternal(args)
        };
    }

    /// <summary>
    ///     Iterates character-by-character over the shortest string, comparing each
    ///     position across all inputs. Returns the common prefix up to the first
    ///     mismatch, or <c>null</c> if the prefix equals the shortest string
    ///     (case-insensitive) or no common prefix is found.
    /// </summary>
    /// <param name="args">Two or more strings to compare.</param>
    /// <returns>
    ///     The longest common prefix, or <c>null</c> if none exists or the prefix
    ///     matches the shortest string entirely (case-insensitive).
    /// </returns>
    private static string? ExtractInternal(string[] args)
    {
        string shortest = args.OrderBy(s => s.Length).First();
        for (int i = 0; i < shortest.Length; i++)
        {
            char c = shortest[i];
            if (args.All(s => s[i] == c))
                continue;

            string match = shortest[..i];
            return match.Equals(shortest, StringComparison.OrdinalIgnoreCase)
                ? match
                : null;
        }

        return shortest;
    }
}