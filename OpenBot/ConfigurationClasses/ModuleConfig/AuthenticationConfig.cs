using YamlDotNet.Serialization;

namespace OpenBot.ConfigurationClasses.ModuleConfig;

internal sealed class AuthenticationConfig
{
    // FIXME: Planned fix: Extensions should be sandboxed in their own process with minimal API access
    [YamlIgnore]
    public string BotToken => Environment.GetEnvironmentVariable("OPENBOT_DISCORD_TOKEN") ?? string.Empty;

}
