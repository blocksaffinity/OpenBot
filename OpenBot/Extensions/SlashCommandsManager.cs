using OpenBot.API;
using OpenBot.API.Commands;
using OpenBot.API.Extensions;

namespace OpenBot.Extensions;

/// <summary>
/// Provides methods to manage SlashCommands for the given extension.
/// </summary>
internal class SlashCommandsManager : ISlashCommandsManager
{
    private readonly ExtensionContext _Context;
    private readonly List<SlashCommand> _RegisteredCommands = [];
    private readonly API.Modules.ISlashCommandsManagerModule _SlashCommandsManagerModule;

    internal SlashCommandsManager(ExtensionContext context)
    {
        _Context = context;
        _SlashCommandsManagerModule = context.SlashCommandsModule;
    }

    private Extension AssociatedExtension => _Context.Extension
        ?? throw new InvalidOperationException("The slash command manager is not bound to an extension yet.");


    public void RegisterCommand(SlashCommand command)
    {
        if (_RegisteredCommands.Contains(command) || _SlashCommandsManagerModule.IsCommandRegistered(command.Name))
        {
            return;
        }
        if (!_SlashCommandsManagerModule.RegisterCommand(command, AssociatedExtension))
            throw new Exception($"Failed to register command /{command.Name} for extension {AssociatedExtension.Name}.");
        _RegisteredCommands.Add(command);
        //AssociatedExtension.Logger.Info($"Registered command /{command.Name} with extension {AssociatedExtension.Name}.");
    }

    public void UnregisterCommand(SlashCommand command)
    {
        if (!_RegisteredCommands.Contains(command) || !_SlashCommandsManagerModule.IsCommandRegistered(command.Name))
        {
            return;
        }
        _RegisteredCommands.Remove(command);
        if (!_SlashCommandsManagerModule.UnregisterCommand(command))
            throw new Exception($"Failed to unregister command /{command.Name} for extension {AssociatedExtension.Name}.");
        AssociatedExtension.Logger.Info($"Unregistered command /{command.Name} with extension {AssociatedExtension.Name}.");
    }

    internal void UnregisterAllCommands()
    {
        int count = _RegisteredCommands.Count;
        if (count > 0)
        {
            _RegisteredCommands.ForEach(cmd => _SlashCommandsManagerModule.UnregisterCommand(cmd));
            _RegisteredCommands.Clear();
            AssociatedExtension.Logger.Info($"Unregistered all ({count}) commands associated with extension {AssociatedExtension.Name}.");
        }
    }
}
