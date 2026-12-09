using OpenBot.API;
using OpenBot.API.Commands;
using OpenBot.API.Extensions;
using OpenBot.API.Modules;

namespace OpenBot.Modules;

internal sealed class SlashCommandsManagerModule : Module, ISlashCommandsManagerModule
{
    // Maps SlashCommands to their Extension owners
    private readonly Dictionary<SlashCommand, Extension> _RegisteredCommands = [];

    internal SlashCommandsManagerModule(ModuleContext ctx) : base(ctx)
    {
        
    }

    
    bool ISlashCommandsManagerModule.RegisterCommand(SlashCommand cmd, Extension ext)
    {
        if (IsCommandRegistered(cmd.Name))
            return false;

        _RegisteredCommands.Add(cmd, ext);
        return true;
    }

    bool ISlashCommandsManagerModule.UnregisterCommand(SlashCommand cmd)
    {
        if (!IsCommandRegistered(cmd.Name))
            return false;

        _RegisteredCommands.Remove(cmd);
        return true;
    }

    // I was half asleep while writing this
    public Extension? GetCommandOwnerOrNull(string name)
    {
        IEnumerable<SlashCommand> filtered = _RegisteredCommands.Keys.Where(ext => ext.Name == name);
        // Something might go wrong, try-catch it
        try
        {
            if (filtered.Any())
            {
                int index = _RegisteredCommands.Keys.ToArray()
                    .IndexOf(filtered.ToArray()[0]);
                return _RegisteredCommands.Values.ToArray()[index];
            }
        }
        catch
        {
            return null;
        }
        return null;
    }

    public bool IsCommandRegistered(string name)
    {
        return _RegisteredCommands.Keys.Any(ext => ext.Name == name);
    }
}