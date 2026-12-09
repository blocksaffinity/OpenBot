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

        string token = config.BotToken;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("Discord token is empty. Set the OPENBOT_DISCORD_TOKEN environment variable.");
        }

        // Discord tokens:
        //  are ~70 characters long
        //  contain 2 . characters (3 sections)
        if (token.Length < 50 || token.Split('.').Length != 3)
        {
            throw new InvalidOperationException("Discord token is invalid. Check the OPENBOT_DISCORD_TOKEN environment variable.");
        }

        return token;
    }
}
