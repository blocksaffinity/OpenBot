using Discord;

namespace OpenBot.API.Commands;

public sealed class SlashCommandContext
{
    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The command interaction.
    /// </summary>
    public ISlashCommandInteraction Interaction { get; }
    public IUser User => Interaction.User;
    public ulong? GuildId => Interaction.GuildId;
    public IReadOnlyCollection<SlashCommandParameter> Parameters { get; }

    public SlashCommandContext(ISlashCommandInteraction interaction, IReadOnlyCollection<SlashCommandParameter> parameters)
    {
        Interaction = interaction;
        Parameters = parameters;
    }

    #region Get Parameter Value or Null

    private IApplicationCommandInteractionDataOption? _GetOption(string name)
    {
        return
            Interaction.Data.Options.FirstOrDefault(
                option => option.Name == name
            );
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>string</b> parameter value by its name, or null if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public string? GetStringOrNull(string name)
    {
        var option = _GetOption(name);

        if (option is null)
            return null;

        if (option.Value is string value)
            return value;

        throw new InvalidOperationException($"Parameter {name} exists, but is of the wrong type (expected string, got {option.Value.GetType()}).");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>long</b> parameter value by its name, or null if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public long? GetIntegerOrNull(string name)
    {
        var option = _GetOption(name);

        if (option is null)
            return null;

        if (option.Value is long value)
            return value;

        throw new InvalidOperationException($"Parameter {name} exists, but is of the wrong type (expected long, got {option.Value.GetType()}).");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>double</b> parameter value by its name, or null if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public double? GetNumberOrNull(string name)
    {
        var option = _GetOption(name);

        if (option is null)
            return null;

        if (option.Value is double value)
            return value;

        throw new InvalidOperationException($"Parameter {name} exists, but is of the wrong type (expected double, got {option.Value.GetType()}).");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>bool</b> parameter value by its name, or null if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public bool? GetBooleanOrNull(string name)
    {
        var option = _GetOption(name);

        if (option is null)
            return null;

        if (option.Value is bool value)
            return value;

        throw new InvalidOperationException($"Parameter {name} exists, but is of the wrong type (expected bool, got {option.Value.GetType()}).");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>IUser</b> parameter value by its name, or null if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public IUser? GetUserOrNull(string name)
    {
        var option = _GetOption(name);

        if (option is null)
            return null;

        if (option.Value is IUser value)
            return value;

        throw new InvalidOperationException($"Parameter {name} exists, but is of the wrong type (expected IUser, got {option.Value.GetType()}).");
    }

    #endregion

    #region Get Parameter Value or Throw

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>string</b> parameter value by its name, or throws InvalidOperationException if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public string GetStringOrThrow(string name)
    {
        return GetStringOrNull(name) 
            ?? throw new InvalidOperationException($"Parameter {name} does not exist.");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>long</b> parameter value by its name, or throws InvalidOperationException if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public long GetIntegerOrThrow(string name)
    {
        return GetIntegerOrNull(name) 
            ?? throw new InvalidOperationException($"Parameter {name} does not exist.");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>double</b> parameter value by its name, or throws InvalidOperationException if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public double GetNumberOrThrow(string name)
    {
        return GetNumberOrNull(name) 
            ?? throw new InvalidOperationException($"Parameter {name} does not exist.");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>bool</b> parameter value by its name, or throws InvalidOperationException if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public bool GetBooleanOrThrow(string name)
    {
        return GetBooleanOrNull(name) 
            ?? throw new InvalidOperationException($"Parameter {name} does not exist.");
    }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// Retrieves the <b>IUser</b> parameter value by its name, or throws InvalidOperationException if not found.<br/>
    /// This method also throws InvalidOperationException if the parameter exists but is of the wrong type.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    public IUser GetUserOrThrow(string name)
    {
        return GetUserOrNull(name) 
            ?? throw new InvalidOperationException($"Parameter {name} does not exist.");
    }

    #endregion
}
