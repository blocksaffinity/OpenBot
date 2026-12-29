using YamlDotNet.Serialization;
using OpenBot.API;
using OpenBot.API.ConfigurationClasses;
using OpenBot.API.Modules;
using OpenBot.Exceptions;
using YamlDotNet.Core;

namespace OpenBot.Modules;

internal sealed class ConfigurationModule : Module, IConfigurationModule
{
    private readonly Dictionary<string, object> configurationCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _configurationLock = new();
    private readonly ISerializer serializer = new SerializerBuilder().Build();
    private readonly IDeserializer deserializer = new DeserializerBuilder().Build();

    internal ConfigurationModule(ModuleContext context) : base(context) { }

    void IConfigurationModule.ClearConfig(string moduleName)
    {
        lock (_configurationLock) configurationCache.Remove(moduleName);
    }

    private string GetConfigPath(string moduleName)
    {
        string root = API.OpenBot.GetRootDirectory();
        if (moduleName.Equals(API.OpenBot.OpenBot_ModuleName, StringComparison.OrdinalIgnoreCase))
            return Path.Combine(root, "config.yml");
        bool isModule = Context.Modules.GetOrNull_IncPrivate(moduleName) is Module
            || moduleName is "Configuration" or "Authentication" or "Discord" or "SlashCommands" or "Extensions" or "CCommandHandler";
        return Path.Combine(root, isModule ? "ModuleConfig" : "ExtensionConfig", moduleName, "config.yml");
    }

    public T GetConfig<T>(string moduleName) where T : class, new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);
        lock (_configurationLock)
        {
            if (configurationCache.TryGetValue(moduleName, out object? cached))
                return cached as T ?? throw new InvalidOperationException($"Configuration for '{moduleName}' is already loaded with a different type. Expected '{typeof(T)}'.");
            T config = LoadConfig<T>(moduleName, GetConfigPath(moduleName));
            configurationCache.Add(moduleName, config);
            return config;
        }
    }

    public void SaveConfig<T>(string moduleName, T config) where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);
        ArgumentNullException.ThrowIfNull(config);
        lock (_configurationLock)
        {
            if (configurationCache.TryGetValue(moduleName, out object? cached) && cached is not T)
                throw new InvalidOperationException($"Configuration for '{moduleName}' is already loaded with a different type. Expected '{typeof(T)}'.");
            Validate(moduleName, config);
            WriteConfig(GetConfigPath(moduleName), config, config is IConfigurationMigratable migratable ? migratable.ConfigurationVersion : 0);
            configurationCache[moduleName] = config;
        }
    }

    public void ReloadConfig<T>(string moduleName) where T : class, new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);
        lock (_configurationLock)
        {
            if (configurationCache.TryGetValue(moduleName, out object? cached) && cached is not T)
                throw new InvalidOperationException($"Configuration for '{moduleName}' is already loaded with a different type. Expected '{typeof(T)}'.");
            configurationCache[moduleName] = LoadConfig<T>(moduleName, GetConfigPath(moduleName));
        }
    }

    private T LoadConfig<T>(string moduleName, string path) where T : class, new()
    {
        if (!File.Exists(path))
        {
            T defaults = new();
            Validate(moduleName, defaults);
            WriteConfig(path, defaults, defaults is IConfigurationMigratable migration ? migration.ConfigurationVersion : 0);
            return defaults;
        }

        T config;
        try
        {
            config = deserializer.Deserialize<T>(File.ReadAllText(path))
                ?? throw new ConfigurationException(moduleName, $"Failed to deserialize {Path.GetFileName(path)}.");
        }
        catch (YamlException ex)
        {
            throw new ConfigurationException(moduleName, $"Failed to deserialize {Path.GetFileName(path)}, please check your configuration.", ex);
        }

        if (config is IConfigurationMigratable migratable)
        {
            int storedVersion = ReadSchemaVersion(path);
            if (storedVersion > migratable.ConfigurationVersion)
                throw new ConfigurationException(moduleName, $"Configuration version {storedVersion} is newer than supported version {migratable.ConfigurationVersion}.");
            if (storedVersion < migratable.ConfigurationVersion)
            {
                object migrated = migratable.MigrateFrom(storedVersion, config)
                    ?? throw new ConfigurationException(moduleName, "Configuration migration returned null.");
                config = migrated as T ?? throw new ConfigurationException(moduleName, "Configuration migration returned an incompatible type.");
                WriteConfig(path, config, migratable.ConfigurationVersion);
            }
        }
        Validate(moduleName, config);
        return config;
    }

    private void Validate<T>(string moduleName, T config)
    {
        if (config is not IConfigurationValidator validator) return;
        string[] errors = validator.ValidateConfiguration().Where(error => !string.IsNullOrWhiteSpace(error)).ToArray();
        if (errors.Length > 0) throw new ConfigurationException(moduleName, "Configuration validation failed: " + string.Join("; ", errors));
    }

    private static int ReadSchemaVersion(string path)
    {
        string sidecar = path + ".schema";
        if (!File.Exists(sidecar)) return 0;
        return int.TryParse(File.ReadAllText(sidecar).Trim(), out int version) && version >= 0
            ? version : throw new InvalidDataException($"Invalid configuration schema version file: {sidecar}");
    }

    private void WriteConfig<T>(string path, T config, int schemaVersion)
    {
        WriteAtomically(path, serializer.Serialize(config));
        WriteAtomically(path + ".schema", schemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static void WriteAtomically(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, content, new System.Text.UTF8Encoding(false));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }
}
