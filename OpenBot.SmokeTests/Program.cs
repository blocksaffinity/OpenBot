using OpenBot.API;
using OpenBot.API.Commands;
using OpenBot.API.Utils;
using Newtonsoft.Json;
using OpenBot.Modules;
using OpenBot.ConfigurationClasses.ModuleConfig;
using YamlDotNet.Serialization;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

SemanticVersion stable = new("1.0.0");
Check(stable.ToString() == "1.0.0", "Stable semantic version formatting failed.");
Check(new SemanticVersion("1.0.0-rc.1") < stable, "Prerelease ordering failed.");
Check(new SemanticVersion("1.0.0+build.5").Equals(stable), "Build metadata must not affect version precedence.");
Check(new SemanticVersion("1.0.1") > stable, "Patch comparison failed.");
Check(APIDetails.ApiVersion.ToString() == "1.0.0" && !APIDetails.ApiPreReleaseVersion, "Released API version is incorrect.");

string scratch = Path.Combine(Path.GetTempPath(), "openbot-smoke-" + Guid.NewGuid().ToString("N"));
try
{
    string file = Path.Combine(scratch, "nested", "data.txt");
    FileUtils.EnsureFileExists(file);
    FileUtils.AddLineToFile("first", file);
    FileUtils.AddLineToFile("second", file);
    Check(File.ReadAllLines(file).SequenceEqual(["first", "second"]), "FileUtils failed to create and append lines.");

    string? oldHome = Environment.GetEnvironmentVariable("OPENBOT_HOME");
    try
    {
        Environment.SetEnvironmentVariable("OPENBOT_HOME", Path.Combine(scratch, "home"));
        Check(OpenBot.API.OpenBot.GetRootDirectory() == Path.Combine(scratch, "home"), "OPENBOT_HOME override failed.");
        Check(Directory.Exists(Path.Combine(scratch, "home")), "Root directory was not created.");
    }
    finally { Environment.SetEnvironmentVariable("OPENBOT_HOME", oldHome); }

    var command = new SlashCommand("Ping", "Ping the bot", _ => Task.CompletedTask,
        userCooldown: TimeSpan.FromSeconds(2), authorizationCheck: _ => Task.FromResult(true));
    Check(command.Name == "ping" && command.UserCooldown == TimeSpan.FromSeconds(2)
        && command.AuthorizationCheck is not null, "Slash command policy options failed.");

    var yaml = new SerializerBuilder().Build();
    var yamlReader = new DeserializerBuilder().Build();
    var authentication = new AuthenticationConfig { BotToken = "test-token-value" };
    string authenticationYaml = yaml.Serialize(authentication);
    var loadedAuthentication = yamlReader.Deserialize<AuthenticationConfig>(authenticationYaml);
    Check(loadedAuthentication?.BotToken == authentication.BotToken, "Authentication BotToken YAML round-trip failed.");

    string extensionDirectory = Path.Combine(scratch, "extension");
    Directory.CreateDirectory(extensionDirectory);
    string assembly = Path.Combine(extensionDirectory, "TestExtension.dll");
    string manifest = Path.Combine(extensionDirectory, "extension.json");
    string privateKey = Path.Combine(scratch, "private.pem");
    string publicKey = Path.Combine(scratch, "public.pem");
    string trusted = Path.Combine(scratch, "trusted");
    File.WriteAllBytes(assembly, [1, 2, 3, 4, 5]);
    File.WriteAllText(manifest, "{\"name\":\"TestExtension\",\"file\":\"TestExtension.dll\",\"version\":\"1.0.0\",\"apiVersion\":\"1.0.0\"}");
    Directory.CreateDirectory(trusted);
    ExtensionSignatures.CreateKeyPair(privateKey, publicKey);
    ExtensionSignatures.SignManifest(manifest, privateKey, "smoke-key");
    File.Copy(publicKey, Path.Combine(trusted, "smoke-key.pem"));
    var metadata = JsonConvert.DeserializeObject<OpenBot.API.Extensions.ExtensionMetadata>(File.ReadAllText(manifest))!;
    Check(ExtensionSignatures.Verify(metadata, assembly, trusted), "A newly signed extension did not verify.");
    File.AppendAllText(assembly, "changed");
    Check(!ExtensionSignatures.Verify(metadata, assembly, trusted), "A modified extension assembly passed signature verification.");
}
finally
{
    if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
}

Console.WriteLine("OpenBot smoke checks passed.");
