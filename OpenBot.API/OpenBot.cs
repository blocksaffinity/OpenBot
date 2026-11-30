namespace OpenBot.API;

public static class OpenBot
{
    /// <summary>
    /// [0.1.0-beta]<br/>
    /// Retrieves the cross-platform root directory of the bot
    /// </summary>
    /// <returns>The absolute path to the root directory of the bot</returns>
    public static string GetRootDirectory()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "blocksaffinity",
            "OpenBot"
        );

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new DirectoryNotFoundException("Failed to get local application folder directory.");
        }

        return path;
    }

    /// <summary>
    /// [0.2.0-beta]<br/>
    /// Refers to the name of the "module" which houses OpenBot's main config files at ./config.yml
    /// </summary>
    public const string OpenBot_ModuleName = "__OpenBot";
}