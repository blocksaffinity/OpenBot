namespace OpenBot.API.ConfigurationClasses;

// ONLY SET DEFAULT VALUES ON NON-REQUIRED ITEMS
// OTHERWISE IT THROWS
// WE WANT IT TO THROW

public class Public_General
{
    public string Prefix { get; set; } = "$";
}

public class Public_Advanced
{
    /// <summary>Allows extensions that do not declare an API version. Extensions execute with the host process permissions.</summary>
    public bool AllowUnversionedExtensions { get; set; } = false;
    /// <summary>Rejects extension assemblies without a valid signature from a key installed under TrustedExtensionKeys.</summary>
    public bool RequireSignedExtensions { get; set; } = false;
}


public sealed class PublicConfig
{
    public Public_General General { get; set; } = new();
    public Public_Advanced Advanced { get; set; } = new();
}
