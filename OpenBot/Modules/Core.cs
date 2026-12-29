using OpenBot.API;
using OpenBot.API.Modules;
using OpenBot.Events;

namespace OpenBot.Modules;

internal class Core : Module
{
    private readonly ModuleManager moduleManager;
    private readonly OpenBotEvents events;

    internal Core(ModuleManager moduleManager, ModuleContext ctx, OpenBotEvents events) : base(ctx)
    {
        this.moduleManager = moduleManager;
        this.events = events;
    }

    internal async Task RunAsync(CancellationToken cancellationToken = default)
    {
        this.Logger.Info("Hello and welcome to OpenBot!");

        this.Logger.Hint($"OpenBot directory: {API.OpenBot.GetRootDirectory()}");

        ModuleContext configContext;
        ModuleContext authContext;
        ModuleContext discordContext;
        ModuleContext slashCommandsContext;
        ModuleContext extensionsContext;
        ModuleContext cchContext;

        ConfigurationModule configurationModule;
        AuthenticationModule authenticationModule;
        DiscordModule discordModule;
        SlashCommandsManagerModule slashCommandsManagerModule;
        ExtensionsManagerModule extensionsManagerModule;
        ConsoleCommandHandlerModule consoleCommandHandlerModule;
        

        try
        {
            // #1 Configuration module
            configContext = new ModuleContext(
                "Configuration",
                LoggingService.GetLogger("Configuration"),
                moduleManager,
                events
            );
            configurationModule = new ConfigurationModule(configContext);
            await moduleManager.Register(configurationModule);

            // #2 Authentication module
            authContext = new ModuleContext(
                "Authentication",
                LoggingService.GetLogger("Authentication"),
                moduleManager,
                events
            );
            authenticationModule = new AuthenticationModule(authContext);
            await moduleManager.Register(authenticationModule);


            // #3 Discord module
            discordContext = new ModuleContext(
                "Discord",
                LoggingService.GetLogger("Discord"),
                moduleManager,
                events
            );
            discordModule = new DiscordModule(discordContext, authenticationModule);
            await moduleManager.Register(discordModule);


            // #4 Slash command manager module
            slashCommandsContext = new ModuleContext(
                "SlashCommands",
                LoggingService.GetLogger("SlashCommands"),
                moduleManager,
                events
            );
            slashCommandsManagerModule = new SlashCommandsManagerModule(slashCommandsContext);
            await moduleManager.Register(slashCommandsManagerModule);


            // #5 Extensions module
            extensionsContext = new ModuleContext(
                "Extensions",
                LoggingService.GetLogger("Extensions"),
                moduleManager,
                events
            );
            extensionsManagerModule = new ExtensionsManagerModule(extensionsContext, events);
            await moduleManager.Register(extensionsManagerModule);


            // #6 ConsoleCommandHandler module
            cchContext = new ModuleContext(
                "CCommandHandler",
                LoggingService.GetLogger("CCommandHandler"),
                moduleManager,
                events
            );
            consoleCommandHandlerModule = new ConsoleCommandHandlerModule(cchContext);
            await moduleManager.Register(consoleCommandHandlerModule);
        }
        catch (Exception ex)
        {
            this.Logger.Fatal($"A module failed to register, startup aborted: {ex}");
            throw new InvalidOperationException("A module failed to register; startup aborted.");
        }

        try
        {
            // Modules are required, so if one fails to start we're gonna stop the entire bot from starting
            await moduleManager.StartAllModulesAsync();   
        }
        catch
        {
            // Don't include the exception itself, already been logged in moduleManager.StartAllModulesAsync()
            this.Logger.Fatal("A module failed to start, startup aborted.");
            events.RaiseBotStopping();
            await moduleManager.StopAllModulesAsync();
            throw new InvalidOperationException("A module failed to start; startup aborted.");
        }

        await extensionsManagerModule.DiscoverAndTryLoadAllExtensionsAsync();

        await extensionsManagerModule.StartAllExtensionsAsync();

        // If there's no extensions loaded
        if (extensionsManagerModule.GetExtensionsCount() < 1)
        {
            this.Logger.Hint("No extensions are loaded! Make sure to add some to give your bot some functionality!");
        }


        if (APIDetails.ApiPreReleaseVersion)
        {
            this.Logger.Warn("This version of the OpenBot API is a beta version. Expect bugs and instability.");
        }

        events.RaiseBotStarted();


        try
        {
            await consoleCommandHandlerModule.CommandHandlerLoop(extensionsManagerModule, moduleManager, cancellationToken);
        }
        finally
        {
            // Bot is now shutting down!
            events.RaiseBotStopping();
            await extensionsManagerModule.StopAllExtensionsAsync();
            await moduleManager.StopAllModulesAsync();
        }
    }
}
