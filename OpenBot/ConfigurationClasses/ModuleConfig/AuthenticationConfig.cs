namespace OpenBot.ConfigurationClasses.ModuleConfig;

internal sealed class AuthenticationConfig
{
    // Keep the long-standing YAML setting working. The environment variable takes precedence
    // when present, so deployments can keep secrets outside the config file.
    public string BotToken { get; set; } = string.Empty;

}
