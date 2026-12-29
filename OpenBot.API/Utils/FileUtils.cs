namespace OpenBot.API.Utils;

/// <summary>
/// Provides file-related utilities for OpenBot modules and extensions.
/// </summary>
public static class FileUtils
{
    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Adds the provided line to a file at the provided path.
    /// </summary>
    /// <param name="line">The line to append to the file</param>
    /// <param name="path">The file path</param>
    public static void AddLineToFile(string line, string path)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        EnsureFileExists(path);
        File.AppendAllText(path, line + Environment.NewLine);
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Ensures a file at the given path exists.
    /// </summary>
    /// <param name="filePath">The target file</param>
    /// /// <exception cref="ArgumentException">Thrown if the given <c>filePath</c> is empty or whitespace.</exception>
    public static void EnsureFileExists(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string? directoryPath = Path.GetDirectoryName(Path.GetFullPath(filePath));
        EnsureDirectoryExists(directoryPath);
        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, string.Empty);
        }
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Ensures a directory of the given path exists.
    /// </summary>
    /// <param name="directoryPath">The target directory</param>
    /// <exception cref="ArgumentException">Thrown if the given <c>directoryPath</c> is empty or whitespace.</exception>
    public static void EnsureDirectoryExists(string? directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
            return;

        Directory.CreateDirectory(directoryPath);
    }
}
