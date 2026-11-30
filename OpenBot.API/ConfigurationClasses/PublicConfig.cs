namespace OpenBot.ConfigurationClasses;

// ONLY SET DEFAULT VALUES ON NON-REQUIRED ITEMS
// OTHERWISE IT THROWS
// WE WANT IT TO THROW

public class Public_General
{
    string Prefix = "$";
}

public class Public_Advanced
{
    // TODO: Implement this!
    //bool AllowUnofficialExtensions = false;
}


public sealed class PublicConfig
{
    Public_General General = new();
    Public_Advanced Advanced = new();
}