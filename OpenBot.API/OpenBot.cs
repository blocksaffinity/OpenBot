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
        string? overridePath = Environment.GetEnvironmentVariable("OPENBOT_HOME");
        string basePath = !string.IsNullOrWhiteSpace(overridePath)
            ? overridePath
            : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(basePath))
            throw new DirectoryNotFoundException("Could not resolve the OpenBot data directory. Set OPENBOT_HOME.");
        string path = !string.IsNullOrWhiteSpace(overridePath)
            ? Path.GetFullPath(basePath)
            : Path.Combine(basePath, "blocksaffinity", "OpenBot");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// [0.2.0-beta]<br/>
    /// Refers to the name of the "module" which houses OpenBot's main config files at ./config.yml
    /// </summary>
    public const string OpenBot_ModuleName = "__OpenBot";
}
