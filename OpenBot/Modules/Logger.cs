using System.Collections.Concurrent;
using OpenBot.API.Modules;
using OpenBot.Utils;

namespace OpenBot.Modules;

internal static class LoggingService
{
    private static readonly object FileLock = new();
    private static StreamWriter? fileWriter;

    static LoggingService()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            lock (FileLock)
            {
                fileWriter?.Dispose();
                fileWriter = null;
            }
        };
    }

    internal static readonly DateTime StartTime = DateTime.Now;

    internal static readonly string LogFilePath = CreateLogFilePath();

    private static string CreateLogFilePath()
    {
        string directory = Path.Combine(API.OpenBot.GetRootDirectory(), "logs");
        Directory.CreateDirectory(directory);
        FileInfo[] oldLogs = new DirectoryInfo(directory).GetFiles("*.log*")
            .OrderByDescending(file => file.LastWriteTimeUtc).Skip(20).ToArray();
        foreach (FileInfo file in oldLogs)
        {
            try { file.Delete(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return Path.Combine(directory, $"{StartTime:yyyy-MM-dd_HH-mm-ss-fffffff}.log");
    }

    internal static readonly ConcurrentDictionary<string, Logger> Loggers = [];

    internal static Logger GetLogger(Module associatedModule)
    {
        return Loggers.GetOrAdd(associatedModule.Name, key => new Logger(associatedModule, LogFilePath));
    }

    internal static Logger GetLogger(string name)
    {
        return Loggers.GetOrAdd(name, key => new Logger(name, LogFilePath));
    }

    internal static void WriteToFile(string line, string path)
    {
        lock (FileLock)
        {
            const long maxLogBytes = 8 * 1024 * 1024;
            if (fileWriter is not null && File.Exists(path) && new FileInfo(path).Length >= maxLogBytes)
            {
                fileWriter.Dispose();
                fileWriter = null;
                File.Move(path, path + ".1", overwrite: true);
            }
            if (fileWriter is null)
            {
                FileUtils.EnsureDirectoryExists(Path.GetDirectoryName(path));
                fileWriter = new StreamWriter(path, append: true, new System.Text.UTF8Encoding(false), bufferSize: 4096);
            }

            fileWriter.WriteLine(line);
            fileWriter.Flush();
        }
    }

    internal static void Flush()
    {
        lock (FileLock)
        {
            fileWriter?.Flush();
            fileWriter?.Dispose();
            fileWriter = null;
        }
    }
}

public class Logger : ILogger
{
    internal string LogFilePath { get; }
    internal string Name { get; }
    internal Module? AssociatedModule { get; }

    internal Logger(Module associatedModule , string logFilePath)
    {
        this.Name = associatedModule.Name;
        this.LogFilePath = logFilePath;
        this.AssociatedModule = associatedModule;
    }

    internal Logger(string name , string logFilePath)
    {
        this.Name = name;
        this.LogFilePath = logFilePath;
    }

    public void Debug(string text) => Log("DEBUG", "&8&l", text);
    public void Info(string text) => Log("INFO", "&9&l", text);
    public void Hint(string text) => Log("HINT", "&e&l", text);
    public void Warn(string text) => Log("WARN", "&6&l", text);
    public void Error(string text) => Log("ERROR", "&c&l", text);
    public void Fatal(string text) => Log("FATAL", "&4&l", text);

    private void Log(string level, string colour, string text)
    {
        DateTime now = DateTime.Now;

        ConsoleUtils.WriteLine(
            $"&7{now:yyyy-MM-dd HH:mm:ss} [{Name,-15}] {colour}{level,-5} &r{text}"
        );

        // Buffered file writing implemented by Codex, 28/11/2026 - 6 Luna Medium
        LoggingService.WriteToFile($"{now:yyyy-MM-dd HH:mm:ss} [{Name,-15}] {level,-5} {text}", LogFilePath);
    }
}
