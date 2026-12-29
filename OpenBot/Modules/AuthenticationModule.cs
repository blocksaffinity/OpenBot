using OpenBot.API;
using OpenBot.ConfigurationClasses.ModuleConfig;

namespace OpenBot.Modules;

internal sealed class AuthenticationModule : PrivateModule
{
    internal AuthenticationModule(ModuleContext context) : base(context)
    {
    }

    internal string GetToken()
    {
        AuthenticationConfig config = this.GetConfig<AuthenticationConfig>();

        string token = Environment.GetEnvironmentVariable("OPENBOT_DISCORD_TOKEN") is { Length: > 0 } environmentToken
            ? environmentToken
            : config.BotToken;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("Discord token is empty. Set BotToken in ModuleConfig/Authentication/config.yml or set OPENBOT_DISCORD_TOKEN.");
        }

        // Discord tokens:
        //  are ~70 characters long
        //  contain 2 . characters (3 sections)
        if (token.Length < 50 || token.Split('.').Length != 3)
        {
            throw new InvalidOperationException("Discord token is invalid. Check BotToken in ModuleConfig/Authentication/config.yml or OPENBOT_DISCORD_TOKEN.");
        }

        return token;
    }
}
