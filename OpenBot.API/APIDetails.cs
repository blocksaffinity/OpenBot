namespace OpenBot.API;

public static class APIDetails
{
    public static readonly SemanticVersion ApiVersion = new(1, 0, 0);
    public static readonly bool ApiPreReleaseVersion = !string.IsNullOrEmpty(ApiVersion.Label);
}
