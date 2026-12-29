using System.Reflection;
using System.Runtime.Loader;

namespace OpenBot.Modules;

internal sealed class ExtensionLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly string _extensionDirectory;
    private static readonly Assembly ApiAssembly = typeof(OpenBot.API.Extensions.Extension).Assembly;

    internal ExtensionLoadContext(string assemblyPath) : base($"OpenBot extension: {Path.GetFileNameWithoutExtension(assemblyPath)}", isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(assemblyPath);
        _extensionDirectory = Path.GetDirectoryName(Path.GetFullPath(assemblyPath))!;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (AssemblyName.ReferenceMatchesDefinition(assemblyName, ApiAssembly.GetName())) return ApiAssembly;
        string? path = _resolver.ResolveAssemblyToPath(assemblyName)
            ?? Path.Combine(_extensionDirectory, assemblyName.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        string? path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName)
            ?? Path.Combine(_extensionDirectory, unmanagedDllName);
        return File.Exists(path) ? LoadUnmanagedDllFromPath(path) : nint.Zero;
    }
}
