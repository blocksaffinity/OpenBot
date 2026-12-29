namespace OpenBot.API.ConfigurationClasses;

/// <summary>Optional contract for validating a configuration after it is loaded.</summary>
public interface IConfigurationValidator
{
    IEnumerable<string> ValidateConfiguration();
}

/// <summary>Optional contract for migrating configuration objects when their schema changes.</summary>
public interface IConfigurationMigratable
{
    int ConfigurationVersion { get; }
    object MigrateFrom(int previousVersion, object previousConfiguration);
}
