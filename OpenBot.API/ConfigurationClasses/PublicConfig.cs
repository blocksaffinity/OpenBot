namespace OpenBot.API.ConfigurationClasses;

// ONLY SET DEFAULT VALUES ON NON-REQUIRED ITEMS
// OTHERWISE IT THROWS
// WE WANT IT TO THROW

public class Public_General
{
    public string Prefix = "$";
}

public class Public_Advanced
{
    // TODO: Implement this!
    //bool AllowUnofficialExtensions = false;
}


public sealed class PublicConfig
{
    public Public_General General = new();
    public Public_Advanced Advanced = new();
}
