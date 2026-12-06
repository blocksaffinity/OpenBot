namespace OpenBot.API.Commands;

public sealed class SlashCommandParameter
{
    public string Name { get; }
    public string Description { get; }
    public SlashCommandOptionType Type { get; }
    public bool IsRequired { get; }

    public SlashCommandParameter(
        string name,
        string description,
        SlashCommandOptionType type,
        bool isRequired = true)
    {
        Name = name;
        Description = description;
        Type = type;
        IsRequired = isRequired;
    }
}