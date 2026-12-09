using OpenBot.API.Commands;
using OpenBot.API.Extensions;

namespace OpenBot.Extensions;

/// <summary>
/// Provides methods to manage SlashCommands for the given extension.
/// </summary>
internal class SlashCommandsManager : ISlashCommandsManager
{
    private readonly Extension _AssociatedExtension;
    private readonly List<SlashCommand> _RegisteredCommands = [];
    private readonly API.Modules.ISlashCommandsManagerModule _SlashCommandsManagerModule;

    internal SlashCommandsManager(Extension extension)
    {
        _AssociatedExtension = extension;
        _SlashCommandsManagerModule = extension.Context.CommandsModule;
    }


    public void RegisterCommand(SlashCommand command)
    {
        if (_RegisteredCommands.Contains(command) || _SlashCommandsManagerModule.IsCommandRegistered(command.Name))
        {
            return;
        }
        if (!_SlashCommandsManagerModule.RegisterCommand(command, _AssociatedExtension))
            throw new Exception($"Failed to register command /{command.Name} for extension {_AssociatedExtension.Name}.");
        _RegisteredCommands.Add(command);
        _AssociatedExtension.Logger.Info($"Registered command /{command.Name} with extension {_AssociatedExtension.Name}.");
    }

    public void UnregisterCommand(SlashCommand command)
    {
        if (!_RegisteredCommands.Contains(command) || !_SlashCommandsManagerModule.IsCommandRegistered(command.Name))
        {
            return;
        }
        _RegisteredCommands.Remove(command);
        if (!_SlashCommandsManagerModule.UnregisterCommand(command))
            throw new Exception($"Failed to unregister command /{command.Name} for extension {_AssociatedExtension.Name}.");
        _AssociatedExtension.Logger.Info($"Unregistered command /{command.Name} with extension {_AssociatedExtension.Name}.");
    }

    internal void UnregisterAllCommands()
    {
        int count = _RegisteredCommands.Count;
        if (count > 0)
        {
            _RegisteredCommands.ForEach(cmd => _SlashCommandsManagerModule.UnregisterCommand(cmd));
            _RegisteredCommands.Clear();
            _AssociatedExtension.Logger.Info($"Unregistered all ({count}) commands associated with extension {_AssociatedExtension.Name}.");
        }
    }
}