using System.Security.Cryptography;
using Newtonsoft.Json;
using OpenBot.API;
using OpenBot.API.Enums;
using OpenBot.API.Extensions;
using OpenBot.API.Modules;
using OpenBot.Events;
using OpenBot.Extensions;
using OpenBot.Utils;

namespace OpenBot.Modules;

internal sealed class ExtensionsManagerModule : Module, IExtensionsManagerModule
{
    private Dictionary<Type, Extension> extensions = [];
    private readonly object _extensionsLock = new();
    private readonly Dictionary<Type, ExtensionLoadContext> loadContexts = [];
    private readonly OpenBotEvents events;
    internal ExtensionsManagerModule(ModuleContext context, OpenBotEvents events) : base(context)
    {
        this.events = events;
    }
    
    /// <summary>
    /// [0.2.0-beta]<br/>
    /// Stops all extensions, unregisters all extensions, discovers extensions again, registers extensions, and starts extensions again.
    /// </summary>
    internal async Task InitiateFullReloadAsync()
    {
        // 1. Stop all
        await StopAllExtensionsAsync();

        IConfigurationModule? configuration = Context.Modules.GetOrNull<IConfigurationModule>();
        foreach (Extension extension in GetExtensions())
        {
            configuration?.ClearConfig(extension.Name);
            extension.Context.ClearHealthChecks();
        }
        UnregisterAllExtensionCommands();
        foreach (ExtensionLoadContext loadContext in loadContexts.Values)
            loadContext.Unload();
        loadContexts.Clear();

        // 2. Unregister all
        lock (_extensionsLock) extensions.Clear();

        // 3. Discover & register
        await DiscoverAndTryLoadAllExtensionsAsync();

        // 4. Start all
        await StartAllExtensionsAsync();
    }

    /// <summary>
    /// [0.2.0-beta]<br/>
    /// Stops all extensions, and starts them back up again.
    /// </summary>
    internal async Task InitiateFullRestartAsync()
    {
        // 1. Stop all
        await StopAllExtensionsAsync();

        // 2. Start all
        await StartAllExtensionsAsync();
    }

    internal async Task DiscoverAndTryLoadAllExtensionsAsync()
    {
        // This doesn't throw
        ExtensionMetadata[] extensionMetas = this.DiscoverExtensions();

        // Assembly loading stuff
        foreach (ExtensionMetadata extensionMeta in extensionMetas)
        {
            if (extensionMeta is null)
            {
                // A log message has already been written [Apparently..?]
                // Just skip this extension
                continue;
            }

            // API version validation
            if (!IsApiCompatible(extensionMeta))
            {
                this.Logger.Warn($"Extension {extensionMeta.name} ({extensionMeta.file}) does not declare an API compatibility range that includes {APIDetails.ApiVersion}; skipping...");
                continue;
            }

            string extensionName = extensionMeta.name ?? string.Empty;
            if (!IsValidExtensionName(extensionName))
            {
                this.Logger.Warn($"Skipped loading extension with invalid or missing name '{extensionName}'.");
                continue;
            }
            ExtensionLoadContext? loadedContext = null;
            try
            {
                string dllFile = extensionMeta.file ?? $"{extensionName}.dll";
                if (Path.GetFileName(dllFile) != dllFile || dllFile is "." or "..")
                    throw new InvalidDataException("Extension metadata 'file' must be a file name within the extension directory.");
                string dllPath = Path.Combine(API.OpenBot.GetRootDirectory(), "Extensions", extensionName, dllFile);
                bool signatureValid = ExtensionSignatures.Verify(extensionMeta, dllPath, Path.Combine(API.OpenBot.GetRootDirectory(), "TrustedExtensionKeys"));
                if (!signatureValid)
                    this.Logger.Warn($"Extension {extensionName} has no valid signature from an installed trusted key.");
                if (Context.MainPublicConfig?.Advanced.RequireSignedExtensions == true && !signatureValid)
                    throw new CryptographicException("Extension signature is missing, invalid, or signed by an untrusted key.");
                (Type[] types, ExtensionLoadContext loadContext) = this.LoadExtensionTypes(dllPath);
                loadedContext = loadContext;
                Extension? extension = null;
                Logger logger = LoggingService.GetLogger(extensionName);


                if (types.Length != 1)
                    throw new InvalidDataException($"An extension assembly must contain exactly one concrete Extension type; found {types.Length}.");
                foreach (Type type in types)
                {
                    ExtensionContext extensionContext = new(
                        name : extensionName,
                        logger : logger,
                        modules : this.Context.Modules,
                        meta : extensionMeta,
                        slashCommandsManagerFactory: context => new SlashCommandsManager(context),
                        events : events,
                        health: DiagnosticsRegistry.Instance,
                        metrics: DiagnosticsRegistry.Instance
                    );
                    try
                    {
                        object? instance = Activator.CreateInstance(type, extensionContext);

                        if (instance is Extension validExtension)
                        {
                            extension = validExtension;
                        }
                    }
                    catch (Exception ex)
                    {
                        // Exceptions can be thrown whilst constructing extensions or modules
                        logger.Error($"Failed to construct extension {extensionName}, it will not be loaded. {ex}");
                        continue;
                    }
                    
                }
                if (extension is not null)
                {
                    try
                    {
                        await this.Register(extension, extensionMeta);
                        bool isRegistered;
                        lock (_extensionsLock) isRegistered = extensions.ContainsKey(extension.GetType());
                        if (isRegistered)
                            loadContexts[extension.GetType()] = loadContext;
                        else
                            loadContext.Unload();
                    }
                    catch
                    {
                        // Don't include the exception itself, already been logged in extensions.Register()
                        extension.Context.ClearHealthChecks();
                        this.Logger.Error($"Failed to register extension {extensionName}, it will not be available.");
                        continue;
                    }
                }
                else
                    loadContext.Unload();
            }
            catch (Exception ex)
            {
                // A failed discovery or constructor must not pin the extension assembly.
                loadedContext?.Unload();
                this.Logger.Warn($"Failed to load extension {extensionName}: {ex}");
            }
        }
    }

    private static bool IsValidExtensionName(string name) =>
        name.Length is > 0 and <= 15 && name is not "." and not ".."
        && name.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private bool IsApiCompatible(ExtensionMetadata metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata.apiVersion))
            return Context.MainPublicConfig?.Advanced.AllowUnversionedExtensions == true;
        try
        {
            SemanticVersion current = APIDetails.ApiVersion;
            SemanticVersion declared = new(metadata.apiVersion);
            if (metadata.minApiVersion is not null || metadata.maxApiVersion is not null)
            {
                if (metadata.minApiVersion is not null && current < new SemanticVersion(metadata.minApiVersion)) return false;
                if (metadata.maxApiVersion is not null && current > new SemanticVersion(metadata.maxApiVersion)) return false;
                return true;
            }
            // Legacy metadata declares the version it was built against. Permit patch updates
            // within the same major/minor ABI line, while respecting explicit ranges above.
            return declared.Major == current.Major && declared.Minor == current.Minor;
        }
        catch (ArgumentException) { return false; }
    }


    private readonly string ExtensionsDirectory = Path.Combine(API.OpenBot.GetRootDirectory(), "Extensions");

    private async Task Register<T>(T extension, ExtensionMetadata metadata) where T : Extension
    {
        // Name length validation
        if (!IsValidExtensionName(extension.Name))
        {
            throw new InvalidOperationException("Extension names must be 1-15 ASCII letters, numbers, '-' or '_'.");
        }

        if (extension.Name.Equals(API.OpenBot.OpenBot_ModuleName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Extension name {extension.Name} is forbidden.");
        }

        // Name taken validation
        lock (_extensionsLock)
        {
            if (extensions.Values.Any(ext => ext.Name.Equals(extension.Name, StringComparison.OrdinalIgnoreCase))
                || extensions.ContainsKey(extension.GetType()) || extensions.ContainsValue(extension))
            {
                this.Logger.Warn($"Extension {extension.Name} is already registered, skipping...");
                return;
            }
        }

        try
        {
            await extension.RegisterAsync();
        }
        catch (Exception ex)
        {
            this.Logger.Error($"Failed to register extension {extension.Name}: {ex}");
            return;
        }

        // Now register the extension
        lock (_extensionsLock)
        {
            if (extensions.ContainsKey(extension.GetType())
                || extensions.Values.Any(existing => existing.Name.Equals(extension.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Extension {extension.Name} was registered concurrently.");
            extensions.Add(extension.GetType(), extension);
        }
        //this.Logger.Info($"Registered extension {extension.Name}");
        
    }

    /// <summary>
    /// Starts all registered extensions
    /// </summary>
    /// <returns></returns>
    internal async Task StartAllExtensionsAsync()
    {
        foreach (Extension extension in GetExtensions())
        {
            if (extension.Status == ExtensionStatus.Started)
            {
                this.Logger.Warn($"Extension {extension.Name} is already started, skipping start...");
                continue;
            }
            try
            {
                await extension.StartAsync();
                events.RaiseExtensionStarted(extension);
                this.Logger.Info($"Started extension {extension.Name}");
            }
            catch (Exception ex)
            {
                this.Logger.Error($"Failed to start extension {extension.Name}: {ex}");
            }
        }
    }

    /// <summary>
    /// Stops all regietered extensions
    /// </summary>
    /// <returns></returns>
    internal async Task StopAllExtensionsAsync()
    {
        foreach (Extension extension in GetExtensions().Reverse())
        {
            if (extension.Status != ExtensionStatus.Started)
            {
                this.Logger.Warn($"Extension {extension.Name} is not started, skipping stop...");
                continue;
            }
            try
            {
                await extension.StopAsync();
                this.Logger.Info($"Stopped extension {extension.Name}");
            }
            catch (Exception ex)
            {
                this.Logger.Error($"Failed to stop extension {extension.Name}: {ex}");
            }
        }
    }

    private ExtensionMetadata[] DiscoverExtensions()
    {
        this.Logger.Debug($"Discovering extensions at {ExtensionsDirectory}...");

        FileUtils.EnsureDirectoryExists(ExtensionsDirectory);

        string[] directories = Directory.GetDirectories(
            ExtensionsDirectory,
            "*",
            SearchOption.TopDirectoryOnly
        );

        List<ExtensionMetadata> metas = [];

        foreach (string directory in directories)
        {
            try
            {
                // Here, directory = "Extensions/possibleExtensionName"
                string extensionName = Path.GetFileName(directory);

                ExtensionMetadata? meta = GetExtensionMetadata(extensionName);

                if (meta is null)
                {
                    this.Logger.Warn($"Could not get metadata for extension {extensionName}, skipping...");
                    continue;
                }
                if (!string.Equals(meta.name, extensionName, StringComparison.OrdinalIgnoreCase))
                {
                    this.Logger.Warn($"Skipping extension folder '{extensionName}': metadata name '{meta.name}' does not match its directory.");
                    continue;
                }

                string requiredExtensionDllPath = Path.Combine(directory, meta.file ?? $"{extensionName}.dll");
                if (File.Exists(requiredExtensionDllPath))
                {
                    metas.Add(meta);
                }
                else
                {
                    this.Logger.Warn($"Skipping loading extension {extensionName}: The extension directory does not contain {meta.file}");
                }
            }
            catch (Exception ex)
            {
                this.Logger.Warn($"Error loading extension: {ex}");
            }
        }

        return metas.ToArray();
    }

    private (Type[] Types, ExtensionLoadContext Context) LoadExtensionTypes(string dllPath)
    {
        var loadContext = new ExtensionLoadContext(dllPath);
        System.Reflection.Assembly assembly;
        try { assembly = loadContext.LoadFromAssemblyPath(dllPath); }
        catch { loadContext.Unload(); throw; }
        Type[] unfilteredTypes;
        try { unfilteredTypes = assembly.GetTypes(); }
        catch { loadContext.Unload(); throw; }

        IEnumerable<Type> filteredTypes = 
            from Type type in unfilteredTypes
            where typeof(Extension).IsAssignableFrom(type)
                && !type.IsAbstract
                && type != typeof(Extension)
            select type;

        return (filteredTypes.ToArray(), loadContext);
    }

    private void UnregisterAllExtensionCommands()
    {
        if (Context.Modules.GetOrNull<ISlashCommandsManagerModule>() is SlashCommandsManagerModule slashCommands)
            foreach (Extension extension in GetExtensions())
                slashCommands.UnregisterCommandsForOwner(extension);
    }









    // == API Exposed Methods ==
    public ExtensionMetadata? GetExtensionMetadata(Extension extension)
    {
        return GetExtensionMetadata(extension.Name);
    }

    public ExtensionMetadata? GetExtensionMetadata(string extensionName)
    {
        if (!IsValidExtensionName(extensionName))
            throw new ArgumentException("Extension name contains unsupported characters.", nameof(extensionName));
        try
        {
            string json = File.ReadAllText(Path.Combine(API.OpenBot.GetRootDirectory(), "Extensions", extensionName, "extension.json"));

            ExtensionMetadata? extensionMetadata = JsonConvert.DeserializeObject<ExtensionMetadata>(json);

            return extensionMetadata;
        }
        catch (Exception ex)
        {
            this.Logger.Warn($"Error getting extension metadata for {extensionName}: {ex}");
            throw new InvalidOperationException($"Failed to get extension metadata for {extensionName}");
        }
    }

    public IReadOnlyCollection<Extension> GetExtensions()
    {
        lock (_extensionsLock) return extensions.Values.ToArray();
    }

    public int GetExtensionsCount()
    {
        lock (_extensionsLock) return extensions.Count;
    }

    public Extension? GetOrNull(string name)
    {
        Extension[] matchedExtensions;
        lock (_extensionsLock)
            matchedExtensions = (
                from Extension extension in extensions.Values
                where extension.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                select extension
            ).ToArray();

        if (matchedExtensions.Length == 1)
        {
            return matchedExtensions[0];
        }
        else if (matchedExtensions.Length > 1)
        {
            this.Logger.Error($"Multiple extensions are registered with a name of '{name}'");
            throw new InvalidOperationException($"There are multiple registered extensions of name '{name}'");
        }

        return null;
    }

    public T? GetOrNull<T>() where T : Extension
    {
        lock (_extensionsLock) return extensions.TryGetValue(typeof(T), out var extension) ? extension as T : null;
    }

    public Extension GetOrThrow(string name)
    {
        Extension[] matchedExtensions;
        lock (_extensionsLock)
            matchedExtensions = (
                from Extension extension in extensions.Values
                where extension.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                select extension
            ).ToArray();

        if (matchedExtensions.Length == 1)
        {
            return matchedExtensions[0];
        }
        else if (matchedExtensions.Length > 1)
        {
            this.Logger.Error($"Multiple extensions are registered with a name of '{name}'");
            throw new InvalidOperationException($"There are multiple registered extensions of name '{name}'");
        }

        throw new InvalidOperationException($"Failed to retrieve extension {name}.");
    }

    public T GetOrThrow<T>() where T : Extension
    {
        lock (_extensionsLock)
            return extensions.TryGetValue(typeof(T), out var extension) && extension is T typed
                ? typed : throw new InvalidOperationException("Failed to retrieve extension.");
    }

    public bool IsRegistered<T>() where T : Extension
    {
        lock (_extensionsLock) return extensions.ContainsKey(typeof(T));
    }

    public bool IsStarted<T>() where T : Extension
    {
        lock (_extensionsLock) return extensions.TryGetValue(typeof(T), out Extension? extension) && extension.Status == ExtensionStatus.Started;
    }

}
