using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using OpenBot.API.Extensions;

namespace OpenBot.Modules;

internal static class ExtensionSignatures
{
    internal static void CreateKeyPair(string privateKeyPath, string publicKeyPath)
    {
        using RSA rsa = RSA.Create(3072);
        File.WriteAllText(privateKeyPath, rsa.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(publicKeyPath, rsa.ExportSubjectPublicKeyInfoPem());
    }

    internal static string GetAssemblyHash(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    internal static byte[] GetPayload(ExtensionMetadata metadata) => Encoding.UTF8.GetBytes(string.Join('\n',
        metadata.name ?? string.Empty, metadata.file ?? string.Empty, metadata.version ?? string.Empty,
        metadata.apiVersion ?? string.Empty, metadata.minApiVersion ?? string.Empty,
        metadata.maxApiVersion ?? string.Empty, metadata.sha256 ?? string.Empty));

    internal static void SignManifest(string manifestPath, string privateKeyPath, string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId) || keyId.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
            throw new ArgumentException("Key ID must contain only ASCII letters, numbers, '-' and '_'.", nameof(keyId));
        var metadata = JsonConvert.DeserializeObject<ExtensionMetadata>(File.ReadAllText(manifestPath))
            ?? throw new InvalidDataException("Extension manifest is empty or invalid.");
        string assemblyName = metadata.file ?? $"{metadata.name}.dll";
        if (Path.GetFileName(assemblyName) != assemblyName || string.IsNullOrWhiteSpace(metadata.name))
            throw new InvalidDataException("Manifest must name an extension and a DLL filename in the same directory.");
        string assemblyPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(manifestPath))!, assemblyName);
        metadata.sha256 = GetAssemblyHash(assemblyPath);
        metadata.signingKey = keyId;
        using RSA rsa = RSA.Create();
        rsa.ImportFromPem(File.ReadAllText(privateKeyPath));
        metadata.signature = Convert.ToBase64String(rsa.SignData(GetPayload(metadata), HashAlgorithmName.SHA256, RSASignaturePadding.Pss));
        string temporaryPath = manifestPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonConvert.SerializeObject(metadata, Formatting.Indented), new UTF8Encoding(false));
            File.Move(temporaryPath, manifestPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    internal static bool Verify(ExtensionMetadata metadata, string assemblyPath, string trustedKeysDirectory)
    {
        if (string.IsNullOrWhiteSpace(metadata.sha256) || string.IsNullOrWhiteSpace(metadata.signature)
            || string.IsNullOrWhiteSpace(metadata.signingKey)
            || metadata.signingKey.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')) return false;
        try
        {
            string actualHash = GetAssemblyHash(assemblyPath);
            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(metadata.sha256), Convert.FromHexString(actualHash))) return false;
            string publicKeyPath = Path.Combine(trustedKeysDirectory, metadata.signingKey + ".pem");
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(File.ReadAllText(publicKeyPath));
            return rsa.VerifyData(GetPayload(metadata), Convert.FromBase64String(metadata.signature), HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }
        catch (Exception ex) when (ex is IOException or FormatException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }
}
