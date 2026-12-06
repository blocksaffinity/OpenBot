namespace OpenBot.ConfigurationClasses.ModuleConfig;

internal sealed class AuthenticationConfig
{
    // FIXME: Very dangerous, no non-beta version can be released until this is fixed:
    //        Extensions have file access so can just pull up the unencrypted token
    // FIXME: Planned fix: Extensions should be sandboxed in their own process with minimal API access
    public string BotToken = "";

}
