using System.Text;
using OpenBot.API;
using OpenBot.Events;
using OpenBot.Modules;

if (args.Length == 4 && args[0] == "--sign-extension")
{
    ExtensionSignatures.SignManifest(args[1], args[2], args[3]);
    return 0;
}
if (args.Length == 3 && args[0] == "--create-signing-key")
{
    ExtensionSignatures.CreateKeyPair(args[1], args[2]);
    return 0;
}
if (args.Length > 0)
{
    Console.Error.WriteLine("Usage: OpenBot [--create-signing-key private.pem public.pem | --sign-extension extension.json private.pem key-id]");
    return 2;
}

Console.OutputEncoding = Encoding.UTF8;
using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    shutdown.Cancel();
};

Logger logger = LoggingService.GetLogger("Program");
OpenBotEvents events = new();
ModuleManager moduleManager = new(events);
var coreContext = new ModuleContext("Core", LoggingService.GetLogger("Core"), moduleManager, events);
Core core = new(moduleManager, coreContext, events);
int exitCode = 0;
try
{
    await core.RunAsync(shutdown.Token);
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
    // Shutdown was requested by the host or terminal.
}
catch (Exception ex)
{
    logger.Fatal($"An uncaught {ex.GetType().Name} occurred: {ex.Message}\n{ex.StackTrace}");
    exitCode = 1;
}
finally { LoggingService.Flush(); }
logger.Info("Goodbye, thanks for using OpenBot!");
return exitCode;
