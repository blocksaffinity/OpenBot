using System.Runtime.Loader;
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

        // 2. Unregister all
        extensions.Clear();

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
        // TODO: Only load verified extensions, maybe by a hash check? (Refer to AuthenticationConfig.cs:7)
        // TODO: Allow loading of unverified extensions with per-extension warnings and/or startup flag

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
            if (extensionMeta.apiVersion != APIDetails.ApiVersion.ToString())
            {
                this.Logger.Warn($"Extension {extensionMeta.name} ({extensionMeta.file}) is compiled for a different API version than OpenBot, skipping...");
                continue;
            }

            string extensionName = extensionMeta.name ?? string.Empty;
            if (string.IsNullOrWhiteSpace(extensionName))
            {
                this.Logger.Warn($"Skipped loading (unknown extension): extension.json does not contain 'name'.");
                continue;
            }
            try
            {
                string dllFile = extensionMeta.file ?? $"{extensionName}.dll";
                string dllPath = Path.Combine(API.OpenBot.GetRootDirectory(), "Extensions", extensionName, dllFile);
                Type[] types = this.LoadExtensionTypes(dllPath: dllPath);
                Extension? extension = null;
                Logger logger = LoggingService.GetLogger(extensionName);


                foreach (Type type in types)
                {
                    ExtensionContext extensionContext = new(
                        name : extensionName,
                        logger : logger,
                        modules : this.Context.Modules,
                        meta : extensionMeta,
                        slashCommandsManagerFactory: context => new SlashCommandsManager(context),
                        events : events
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
                    }
                    catch
                    {
                        // Don't include the exception itself, already been logged in extensions.Register()
                        this.Logger.Error($"Failed to register extension {extensionName}, it will not be available.");
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                this.Logger.Warn($"Failed to load extension {extensionName}: {ex}");
            }
        }
    }


    private readonly string ExtensionsDirectory = Path.Combine(API.OpenBot.GetRootDirectory(), "Extensions");

    private async Task Register<T>(T extension, ExtensionMetadata metadata) where T : Extension
    {
        // Name length validation
        if (extension.Name.Length > 15)
        {
            throw new InvalidOperationException("Extension names cannot be longer than 15 characters!");
        }

        if (extension.Name.Equals(API.OpenBot.OpenBot_ModuleName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Extension name {extension.Name} is forbidden.");
        }

        // Name taken validation
        if (extensions.Values.ToList().Where(ext => ext.Name == extension.Name).ToArray().Length != 0
            || extensions.ContainsKey(extension.GetType())
            || extensions.ContainsValue(extension))
        {
            this.Logger.Warn($"Extension {extension.Name} is already registered, skipping...");
            return;
        }

        try
        {
            await extension.RegisterAsync();
            events.RaiseExtensionStarted(extension);
        }
        catch (Exception ex)
        {
            this.Logger.Error($"Failed to register extension {extension.Name}: {ex}");
            return;
        }

        // Now register the extension
        extensions.Add(extension.GetType(), extension);
        //this.Logger.Info($"Registered extension {extension.Name}");
        
    }

    /// <summary>
    /// Starts all registered extensions
    /// </summary>
    /// <returns></returns>
    internal async Task StartAllExtensionsAsync()
    {
        foreach (Extension extension in extensions.Values)
        {
            if (extension.Status == ExtensionStatus.Started)
            {
                this.Logger.Warn($"Extension {extension.Name} is already started, skipping start...");
                continue;
            }
            try
            {
                await extension.StartAsync();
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
        foreach (Extension extension in extensions.Values.Reverse())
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

        List<string> metaFiles = [];
        List<string> dllFiles = [];
        List<ExtensionMetadata> metas = [];

        foreach (string directory in directories)
        {
            try
            {
                // Here, directory = "Extensions/possibleExtensionName"
                string extensionName = Path.GetFileName(directory);

                string requiredExtensionMetadataPath = Path.Combine(directory, "extension.json");
                ExtensionMetadata? meta = GetExtensionMetadata(extensionName);

                if (meta is null)
                {
                    this.Logger.Warn($"Could not get metadata for extension {extensionName}, skipping...");
                    continue;
                }

                string requiredExtensionDllPath = Path.Combine(directory, meta.file ?? $"{extensionName}.dll");
                if (File.Exists(requiredExtensionDllPath))
                {
                    metas.Add(meta);
                    metaFiles.Add(requiredExtensionMetadataPath);
                    dllFiles.Add(requiredExtensionDllPath);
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

    private Type[] LoadExtensionTypes(string dllPath)
    {
        // TODO: AssemblyLoadContext.Default is temporary!!
        System.Reflection.Assembly assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(dllPath);
        Type[] unfilteredTypes = assembly.GetTypes();

        IEnumerable<Type> filteredTypes = 
            from Type type in unfilteredTypes
            where typeof(Extension).IsAssignableFrom(type)
                && !type.IsAbstract
                && type != typeof(Extension)
            select type;

        return filteredTypes.ToArray();
    }









    // == API Exposed Methods ==
    public ExtensionMetadata? GetExtensionMetadata(Extension extension)
    {
        return GetExtensionMetadata(extension.Name);
    }

    public ExtensionMetadata? GetExtensionMetadata(string extensionName)
    {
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
        return extensions.Values;
    }

    public int GetExtensionsCount()
    {
        return extensions.Distinct().Count();
    }

    public Extension? GetOrNull(string name)
    {
        Extension[] matchedExtensions = 
            (
                from Extension extension in extensions.Values
                where extension.Name == name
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
        return extensions.TryGetValue(typeof(T), out var extension)
            ? extension as T
            : null;
    }

    public Extension GetOrThrow(string name)
    {
        Extension[] matchedExtensions = 
            (
                from Extension extension in extensions.Values
                where extension.Name == name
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
        extensions.TryGetValue(typeof(T), out var extension);
        return extension as T ?? throw new InvalidOperationException("Failed to retrieve extension.");
    }

    public bool IsRegistered<T>() where T : Extension
    {
        return extensions.ContainsKey(typeof(T));
    }

    public bool IsStarted<T>() where T : Extension
    {
        return extensions.ContainsKey(typeof(T)) && extensions[typeof(T)].Status == ExtensionStatus.Started;
    }
}
