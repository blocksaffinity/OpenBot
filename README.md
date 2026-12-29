# OpenBot

OpenBot 1.0.0 is an open-source Discord bot framework written in C#/.NET. The host provides a shared Discord client, configuration, logging, module and extension lifecycles, health and metrics registries, and slash-command routing. Extensions add bot features independently from the host.

## Features

- Module and extension lifecycle management with graceful shutdown and headless operation.
- Collectible extension load contexts with dependency resolution for extension-local dependencies.
- API compatibility ranges and optional RSA-PSS signatures for extension assemblies.
- Slash commands with typed parameters, authorization callbacks, and per-user cooldowns.
- YAML configuration with validation hooks, migration hooks, schema tracking, and atomic writes.
- Extension-scoped health checks and metrics, available from the console with `health` and `metrics`.
- Rotating, retained run logs and an API that can be packed as a NuGet package.

## Quick start

Build from this repository root:

```bash
dotnet build OpenBot.slnx -m:1
```

The runtime data directory is printed at startup. By default it is under the platform's local application data directory; set `OPENBOT_HOME` to choose another location. The Discord token can stay in `ModuleConfig/Authentication/config.yml` as `BotToken`, or be supplied with `OPENBOT_DISCORD_TOKEN` (which takes precedence).

Run the host:

```bash
dotnet run --project OpenBot/OpenBot.csproj
```

When stdin or stdout is redirected, the host runs headlessly and shuts down on Ctrl+C or host cancellation.

## Extensions

Build extensions against `OpenBot.API` 1.0.0 and declare `"apiVersion": "1.0.0"` in `extension.json`. The host accepts versions in the same major/minor API line unless the manifest specifies `minApiVersion` or `maxApiVersion`.

To require signed extensions, set `Advanced.RequireSignedExtensions: true` in the root `config.yml`. Generate a publisher key pair with `--create-signing-key`, sign each manifest and DLL with `--sign-extension`, and install trusted public keys in `TrustedExtensionKeys/`. Signatures establish publisher trust and DLL integrity; extension code still runs in the host process, so only install code you trust.

See the [OpenBot documentation](https://blocksaffinity.com/OpenBot-Documentation/) and the [official extensions repository](https://github.com/blocksaffinity/OpenBot-OfficialExtensions).

## Build and test

```bash
dotnet build OpenBot.slnx
dotnet run --project OpenBot.SmokeTests/OpenBot.SmokeTests.csproj
dotnet build ../OfficialExtensions/OpenBot-OfficialExtensions.slnx
```

## License

See [LICENSE](LICENSE) for licensing information.
