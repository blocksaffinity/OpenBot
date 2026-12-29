using System.Text.RegularExpressions;
using Discord;
using Discord.WebSocket;
using OpenBot.API;
using OpenBot.API.Commands;
using OpenBot.API.Enums;
using OpenBot.API.Extensions;
using OpenBot.API.Modules;

namespace OpenBot.Modules;

internal sealed class SlashCommandsManagerModule : Module, ISlashCommandsManagerModule
{
    private static readonly Regex CommandNamePattern = new("^[a-z0-9_-]{1,32}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly Dictionary<SlashCommand, Extension> _registeredCommands = [];
    private readonly Dictionary<(string Command, ulong UserId), DateTimeOffset> _lastUses = [];
    private readonly object _commandsLock = new();
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private readonly TaskCompletionSource<bool> _clientReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task _syncTask = Task.CompletedTask;
    private volatile bool _commandsPublished;

    internal SlashCommandsManagerModule(ModuleContext ctx) : base(ctx) { }

    protected override Task OnStartAsync()
    {
        var client = Context.DiscordModule!.Client;
        client.InteractionCreated += OnInteractionCreatedAsync;
        client.Ready += OnDiscordReady;
        if (client.ConnectionState == ConnectionState.Connected && client.CurrentUser is not null)
            _clientReady.TrySetResult(true);
        Context.Events.BotStarted += OnBotStarted;
        return Task.CompletedTask;
    }

    protected override async Task OnStopAsync()
    {
        Context.Events.BotStarted -= OnBotStarted;
        var client = Context.DiscordModule!.Client;
        client.InteractionCreated -= OnInteractionCreatedAsync;
        client.Ready -= OnDiscordReady;

        Task pendingSync;
        lock (_commandsLock)
            pendingSync = _syncTask;
        await pendingSync;
    }

    bool ISlashCommandsManagerModule.RegisterCommand(SlashCommand cmd, Extension ext)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        ArgumentNullException.ThrowIfNull(ext);

        // Build once during registration to catch invalid Discord metadata before it reaches the REST call.
        _ = ToDiscordProperties(cmd);

        lock (_commandsLock)
        {
            if (_registeredCommands.Keys.Any(existing => existing.Name.Equals(cmd.Name, StringComparison.OrdinalIgnoreCase)))
                return false;

            _registeredCommands.Add(cmd, ext);
        }

        Logger.Info($"Registered slash command /{cmd.Name} for extension {ext.Name}.");
        if (_commandsPublished)
            QueueSynchronization();
        return true;
    }

    bool ISlashCommandsManagerModule.UnregisterCommand(SlashCommand cmd)
    {
        ArgumentNullException.ThrowIfNull(cmd);

        bool removed;
        lock (_commandsLock)
            removed = _registeredCommands.Remove(cmd);

        if (!removed)
            return false;

        Logger.Info($"Unregistered slash command /{cmd.Name}.");
        if (_commandsPublished)
            QueueSynchronization();
        return true;
    }

    public Extension? GetCommandOwnerOrNull(string name)
    {
        lock (_commandsLock)
        {
            foreach ((SlashCommand command, Extension owner) in _registeredCommands)
                if (command.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return owner;
        }

        return null;
    }

    public bool IsCommandRegistered(string name)
    {
        lock (_commandsLock)
            return _registeredCommands.Keys.Any(command => command.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private void OnBotStarted(object? sender, EventArgs args)
    {
        _commandsPublished = true;
        QueueSynchronization();
    }

    private Task OnDiscordReady()
    {
        _clientReady.TrySetResult(true);
        return Task.CompletedTask;
    }

    private void QueueSynchronization()
    {
        lock (_commandsLock)
            _syncTask = SynchronizeCommandsAsync();
    }

    private async Task SynchronizeCommandsAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            await _clientReady.Task.WaitAsync(TimeSpan.FromSeconds(60));

            SlashCommand[] commands;
            lock (_commandsLock)
                commands = _registeredCommands.Keys.OrderBy(command => command.Name, StringComparer.Ordinal).ToArray();

            var properties = commands.Select(ToDiscordProperties).ToArray();
            await Context.DiscordModule!.Client.BulkOverwriteGlobalApplicationCommandsAsync(properties);
            Logger.Info($"Published {properties.Length} global slash command(s) to Discord.");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to publish slash commands to Discord: {ex}");
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task OnInteractionCreatedAsync(SocketInteraction interaction)
    {
        if (interaction is not ISlashCommandInteraction slashInteraction)
            return;

        SlashCommand? command = null;
        Extension? owner = null;
        try
        {
            lock (_commandsLock)
            {
                foreach ((SlashCommand registeredCommand, Extension registeredOwner) in _registeredCommands)
                {
                    if (!registeredCommand.Name.Equals(slashInteraction.Data.Name, StringComparison.OrdinalIgnoreCase))
                        continue;
                    command = registeredCommand;
                    owner = registeredOwner;
                    break;
                }
            }

            if (command is null || owner?.Status != ExtensionStatus.Started)
            {
                if (!slashInteraction.HasResponded)
                    await slashInteraction.RespondAsync("This command is not currently available.", ephemeral: true);
                return;
            }

            var commandContext = new SlashCommandContext(slashInteraction, command.Parameters);
            if (command.AuthorizationCheck is not null && !await command.AuthorizationCheck(commandContext))
            {
                await slashInteraction.RespondAsync("You do not have permission to use this command.", ephemeral: true);
                return;
            }
            if (IsOnCooldown(command, slashInteraction.User.Id, out TimeSpan remaining))
            {
                await slashInteraction.RespondAsync($"Try this command again in {Math.Ceiling(remaining.TotalSeconds)} seconds.", ephemeral: true);
                return;
            }
            await command.Handler(commandContext);
            if (!slashInteraction.HasResponded)
                await slashInteraction.RespondAsync("The command finished without sending a response.", ephemeral: true);
        }
        catch (Exception ex)
        {
            string commandName = command?.Name ?? slashInteraction.Data.Name;
            Logger.Error($"Slash command /{commandName} failed{(owner is null ? string.Empty : $" in extension {owner.Name}")}: {ex}");
            try
            {
                if (!slashInteraction.HasResponded)
                    await slashInteraction.RespondAsync("An error occurred while running this command.", ephemeral: true);
            }
            catch (Exception responseException)
            {
                Logger.Error($"Could not send the error response for slash command /{commandName}: {responseException}");
            }
        }
    }

    private bool IsOnCooldown(SlashCommand command, ulong userId, out TimeSpan remaining)
    {
        remaining = TimeSpan.Zero;
        if (command.UserCooldown == TimeSpan.Zero) return false;
        lock (_commandsLock)
        {
            var key = (command.Name, userId);
            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (_lastUses.TryGetValue(key, out DateTimeOffset lastUse))
            {
                remaining = command.UserCooldown - (now - lastUse);
                if (remaining > TimeSpan.Zero) return true;
            }
            _lastUses[key] = now;
            return false;
        }
    }

    internal void UnregisterCommandsForOwner(Extension owner)
    {
        lock (_commandsLock)
        {
            foreach (SlashCommand command in _registeredCommands.Where(pair => ReferenceEquals(pair.Value, owner)).Select(pair => pair.Key).ToArray())
            {
                _registeredCommands.Remove(command);
                _lastUses.Keys.Where(key => key.Command.Equals(command.Name, StringComparison.OrdinalIgnoreCase)).ToList().ForEach(key => _lastUses.Remove(key));
            }
        }
        if (_commandsPublished) QueueSynchronization();
    }

    private static SlashCommandProperties ToDiscordProperties(SlashCommand command)
    {
        if (!CommandNamePattern.IsMatch(command.Name))
            throw new ArgumentException($"Slash command name '{command.Name}' must contain 1-32 lowercase letters, numbers, hyphens, or underscores.", nameof(command));
        if (string.IsNullOrWhiteSpace(command.Description) || command.Description.Length > 100)
            throw new ArgumentException($"Slash command /{command.Name} must have a description between 1 and 100 characters.", nameof(command));
        if (command.Parameters.Count > 25)
            throw new ArgumentException($"Slash command /{command.Name} cannot have more than 25 parameters.", nameof(command));

        var builder = new SlashCommandBuilder()
            .WithName(command.Name)
            .WithDescription(command.Description);
        var seenParameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (SlashCommandParameter parameter in command.Parameters)
        {
            if (!seenParameterNames.Add(parameter.Name))
                throw new ArgumentException($"Slash command /{command.Name} has duplicate parameter '{parameter.Name}'.", nameof(command));
            if (string.IsNullOrWhiteSpace(parameter.Name) || parameter.Name.Length > 32)
                throw new ArgumentException($"Slash command /{command.Name} has an invalid parameter name.", nameof(command));
            if (string.IsNullOrWhiteSpace(parameter.Description) || parameter.Description.Length > 100)
                throw new ArgumentException($"Parameter '{parameter.Name}' in /{command.Name} must have a description between 1 and 100 characters.", nameof(command));

            builder.AddOption(parameter.Name, ToDiscordOptionType(parameter.Type), parameter.Description, parameter.IsRequired);
        }

        return builder.Build();
    }

    private static ApplicationCommandOptionType ToDiscordOptionType(SlashCommandOptionType type) => type switch
    {
        SlashCommandOptionType.String => ApplicationCommandOptionType.String,
        SlashCommandOptionType.Integer => ApplicationCommandOptionType.Integer,
        SlashCommandOptionType.Number => ApplicationCommandOptionType.Number,
        SlashCommandOptionType.Boolean => ApplicationCommandOptionType.Boolean,
        SlashCommandOptionType.User => ApplicationCommandOptionType.User,
        SlashCommandOptionType.Channel => ApplicationCommandOptionType.Channel,
        SlashCommandOptionType.Role => ApplicationCommandOptionType.Role,
        SlashCommandOptionType.Mentionable => ApplicationCommandOptionType.Mentionable,
        SlashCommandOptionType.Attachment => ApplicationCommandOptionType.Attachment,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported slash command parameter type.")
    };
}
