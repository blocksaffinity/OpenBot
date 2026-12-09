using OpenBot.API.Commands;
using OpenBot.API.Extensions;

namespace OpenBot.API.Modules;

public interface ISlashCommandsManagerModule : IModule
{
    /// <summary>
    /// Registers a <c>SlashCommand</c> with the given <c>Extension</c> owner.
    /// </summary>
    /// <param name="cmd">The <c>SlashCommand</c> to register</param>
    /// <param name="ext">The <c>Extension</c> which owns the command</param>
    /// <returns>True if the command successfully registered, otherwise false. This method can return false if the command is already registered.</returns>
    internal bool RegisterCommand(SlashCommand cmd, Extension ext); // Internal-only method!

    /// <summary>
    /// Unegisters the given <c>SlashCommand</c>.
    /// </summary>
    /// <param name="cmd">The <c>SlashCommand</c> to unregister</param>
    /// <returns>True if the command successfully unregistered, otherwise false. This method can return false if the command is not initially registered.</returns>
    internal bool UnregisterCommand(SlashCommand cmd); // Internal-only method!

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Determines if a SlashCommand of the given name (/name) is registered.<br/>
    /// If it is, you cannot register a SlashCommand under that name. This is checked during registration.
    /// </summary>
    /// <param name="name">The name (/name) of the SlashCommand</param>
    /// <returns>True if the SlashCommand is registered, otherwise, false.</returns>
    bool IsCommandRegistered(string name);

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the owner (<c>Extension</c>) of a SlashCommand of the given name.
    /// </summary>
    /// <param name="name">The name (/name) of the SlashCommand</param>
    /// <returns>The <c>Extension</c> which has registered (owns) the SlashCommand, or <c>null</c> if the SlashCommand is not registered.</returns>
    Extension? GetCommandOwnerOrNull(string name);
}