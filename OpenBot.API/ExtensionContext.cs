using OpenBot.API.Enums;
using OpenBot.API.Events;
using OpenBot.API.Extensions;
using OpenBot.API.Modules;
using OpenBot.API.ConfigurationClasses;
using OpenBot.API.Diagnostics;

namespace OpenBot.API;

/// <summary>
/// Prodives useful context for an extension
/// </summary>
public sealed class ExtensionContext
{
    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The extension's metadata (from its extension.json).
    /// </summary>
    public ExtensionMetadata Metadata { get; }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The name of the extension.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The ILogger instance associated with the extension.
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The IModuleManager for OpenBot to interact with modules.
    /// </summary>
    public IModuleManager Modules { get; }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The globally registered IExtensionsManagerModule module.
    /// </summary>
    public IExtensionsManagerModule Extensions { get; }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The globally registered IDiscordModule module.
    /// </summary>
    public IDiscordModule DiscordModule { get; set; }
    
    /// <summary>
    /// [0.1.0-beta]<br/>
    /// The globally registered IConfigurationModule module.
    /// </summary>
    public IConfigurationModule ConfigurationModule { get; set; }
    
    /// <summary>
    /// [0.2.0-beta]<br/>
    /// The instance of the IOpenBotEvents.
    /// </summary>
    public IOpenBotEvents Events { get; }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The globally registered ISlashCommandsManagerModule module.
    /// </summary>
    public ISlashCommandsManagerModule SlashCommandsModule { get; }

    /// <summary>
    /// [0.3.0-beta]<br/>
    /// The Extension's SlashCommandManager interface used to register commands.
    /// </summary>
    public ISlashCommandsManager SlashCommandsManager { get; }

    // Assigned by Extension's base constructor once the extension instance exists.
    // The slash command manager is created earlier, while the extension constructor
    // still needs this context.
    public Extension? Extension { get; internal set; }

    /// <summary>
    /// [0.2.0-beta]<br/>
    /// OpenBot's main public configuration.
    /// </summary>
    public PublicConfig MainPublicConfig { get; }
    public IHealthRegistry Health { get; }
    public IMetricsRegistry Metrics { get; }



    #region Retrieval methods

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// Retrieves the status of any desired module by name.
    /// </summary>
    /// <param name="moduleName">The name of the module</param>
    /// <returns>The module's status, or null if the module is not registered</returns>
    public ModuleStatus? GetModuleStatus(string moduleName)
    {
        return this.Modules.GetOrNull(moduleName)?.Status;
    }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// Retrieves the status of the desired module by its type.
    /// </summary>
    /// <typeparam name="T">The type of the desired module</typeparam>
    /// <exception cref="InvalidOperationException">Thrown if a module of the given type does not exist</exception>
    /// <returns>The module's status, or throws InvalidOperationException if not registered</returns>
    public ModuleStatus GetModuleStatus<T>() where T : class, IModule
    {
        return this.Modules.GetOrThrow<T>().Status;
    }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// Retrieves the status of any desired extension by name
    /// </summary>
    /// <param name="extensionName">The name of the extension</param>
    /// <returns>The extension's status, or null if the extension is not registered</returns>
    public ExtensionStatus? GetStatus(string extensionName)
    {
        return this.Extensions.GetOrNull(extensionName)?.Status;
    }

    /// <summary>
    /// [0.1.0-beta]<br/>
    /// Retrieves the status of the desired extension by its type
    /// </summary>
    /// <typeparam name="T">The type of the desired extension</typeparam>
    /// <exception cref="InvalidOperationException">Thrown if an extension of the given type does not exist</exception>
    /// <returns>The extension's status, or throws InvalidOperationException if not registered</returns>
    public ExtensionStatus GetStatus<T>() where T : Extension
    {
        return this.Extensions.GetOrThrow<T>().Status;
    }

    #endregion



    public ExtensionContext(
        string name,
        ILogger logger,
        IModuleManager modules,
        ExtensionMetadata meta,
        Func<ExtensionContext, ISlashCommandsManager> slashCommandsManagerFactory,
        IOpenBotEvents events,
        IHealthRegistry health,
        IMetricsRegistry metrics)
    {
        Name = name;
        Logger = logger;
        Modules = modules;
        Metadata = meta;
        Events = events;
        Health = new ScopedHealthRegistry(name, health);
        Metrics = new ScopedMetricsRegistry(name, metrics);

        // If any module is not registered upon the construction of ExtensionContext, the class will not contruct,
        // and therefore the extension will not load.
        // This means all of these modules are REQUIRED to have been registered BEFORE the registration of any extension.
        Extensions = Modules.GetOrThrow<IExtensionsManagerModule>();
        DiscordModule = Modules.GetOrThrow<IDiscordModule>();
        ConfigurationModule = Modules.GetOrThrow<IConfigurationModule>();
        SlashCommandsModule = Modules.GetOrThrow<ISlashCommandsManagerModule>();
        SlashCommandsManager = slashCommandsManagerFactory(this);
        

        MainPublicConfig = ConfigurationModule.GetConfig<PublicConfig>(OpenBot.OpenBot_ModuleName);
    }

    internal void ClearHealthChecks()
    {
        if (Health is ScopedHealthRegistry scoped) scoped.Clear();
    }

    private sealed class ScopedHealthRegistry(string owner, IHealthRegistry inner) : IHealthRegistry
    {
        private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _sync = new();
        public void Register(IHealthCheck check)
        {
            string name = $"{owner}.{check.Name}";
            var scoped = new ScopedCheck(name, check);
            inner.Register(scoped);
            lock (_sync) _names.Add(name);
        }
        public bool Unregister(string name)
        {
            string scopedName = $"{owner}.{name}";
            lock (_sync) _names.Remove(scopedName);
            return inner.Unregister(scopedName);
        }
        public IReadOnlyCollection<IHealthCheck> GetChecks() => inner.GetChecks().Where(check => check.Name.StartsWith(owner + ".", StringComparison.OrdinalIgnoreCase)).ToArray();
        internal void Clear()
        {
            string[] names;
            lock (_sync) { names = _names.ToArray(); _names.Clear(); }
            foreach (string name in names) inner.Unregister(name);
        }
        private sealed class ScopedCheck(string name, IHealthCheck innerCheck) : IHealthCheck
        {
            public string Name => name;
            public async ValueTask<HealthCheckResult> CheckAsync(CancellationToken cancellationToken = default)
            {
                HealthCheckResult result = await innerCheck.CheckAsync(cancellationToken);
                return result with { Name = name };
            }
        }
    }

    private sealed class ScopedMetricsRegistry(string owner, IMetricsRegistry inner) : IMetricsRegistry
    {
        private string Prefix(string name) => $"extension.{owner}.{name}";
        public void IncrementCounter(string name, long amount = 1) => inner.IncrementCounter(Prefix(name), amount);
        public void SetGauge(string name, double value) => inner.SetGauge(Prefix(name), value);
        public IReadOnlyDictionary<string, double> Snapshot() => inner.Snapshot()
            .Where(pair => pair.Key.StartsWith($"extension.{owner}.", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
