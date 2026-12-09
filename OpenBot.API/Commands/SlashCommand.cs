using Discord;

namespace OpenBot.API.Commands;

public sealed class SlashCommand
{
    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The name of the slash command (/<name>). Cannot contain spaces.<br/>
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The description of the slash command.<br/>
    /// This is shown within Discord, next to the command name
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The asynchronous handler of the slash command.
    /// </summary>
    public Func<SlashCommandContext, Task> Handler { get; }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The parameters this command accepts.
    /// </summary>
    public IReadOnlyCollection<SlashCommandParameter> Parameters { get; }
    
    public SlashCommand(string name, string description, Func<SlashCommandContext, Task> handler, IReadOnlyCollection<SlashCommandParameter>? parameters = null)
    {
        Name = name.ToLower();
        Description = description;
        Handler = handler;
        Parameters = parameters ?? [];
    }
}