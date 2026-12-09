using OpenBot.API.Commands;

namespace OpenBot.API.Extensions;

/// <summary>
/// Provides methods of managing SlashCommands associated with your extension.
/// </summary>
public interface ISlashCommandsManager
{
    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Registers a SlashCommand with the associated Extension.<br/>
    /// If the SlashCommand is already registered, the process is skipped.
    /// </summary>
    void RegisterCommand(SlashCommand command);

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Unregisters a SlashCommand with the associated Extension.<br/>
    /// If the SlashCommand is not registered, the process is skipped.
    /// </summary>
    void UnregisterCommand(SlashCommand command);
}