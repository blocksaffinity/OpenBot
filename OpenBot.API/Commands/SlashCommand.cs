namespace OpenBot.API.Commands;

public sealed class SlashCommand
{
    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The name of the slash command (the command name). Cannot contain spaces.<br/>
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
    /// <summary>Minimum delay between uses by the same user. Zero disables command-level limiting.</summary>
    public TimeSpan UserCooldown { get; }
    /// <summary>Optional asynchronous authorization check. Returning false blocks the handler.</summary>
    public Func<SlashCommandContext, Task<bool>>? AuthorizationCheck { get; }
    
    public SlashCommand(string name, string description, Func<SlashCommandContext, Task> handler,
        IReadOnlyCollection<SlashCommandParameter>? parameters = null, TimeSpan? userCooldown = null,
        Func<SlashCommandContext, Task<bool>>? authorizationCheck = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(handler);
        Name = name.ToLowerInvariant();
        Description = description;
        Handler = handler;
        Parameters = parameters ?? [];
        UserCooldown = userCooldown ?? TimeSpan.Zero;
        if (UserCooldown < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(userCooldown));
        AuthorizationCheck = authorizationCheck;
    }
}
