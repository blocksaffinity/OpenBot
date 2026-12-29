# OpenBot.API 1.0.0

`OpenBot.API` is the public contract used to build OpenBot modules and extensions. It provides lifecycle base classes and contexts, Discord and configuration service interfaces, slash commands, events, extension metadata, file and time utilities, health checks, and extension-scoped metrics.

## Reference the API

For development in the OpenBot source tree, add a project reference:

```xml
<ProjectReference Include="../../OpenBot/OpenBot.API/OpenBot.API.csproj" />
```

The API project is packable as `OpenBot.API` version 1.0.0. When published, reference that package with `dotnet add package OpenBot.API --version 1.0.0`.

## Compatibility

Declare `apiVersion: "1.0.0"` in your extension's `extension.json`. An extension can also set `minApiVersion` and `maxApiVersion` to declare a supported range. API additions in this release include semantic version comparison, command authorization and cooldowns, configuration validation and migration contracts, and health and metrics interfaces.

## Runtime security

OpenBot can require RSA-PSS signatures for extension assemblies and manifests. A valid signature verifies the publisher key and the signed DLL hash. Extensions execute in the OpenBot process; signature verification does not sandbox their access to files, network, or environment variables. Install only extensions from publishers you trust.

## Documentation

See the [extension development guide](https://blocksaffinity.com/OpenBot-Documentation/essentials/extension), [slash command guide](https://blocksaffinity.com/OpenBot-Documentation/essentials/slash-commands), and [diagnostics guide](https://blocksaffinity.com/OpenBot-Documentation/essentials/diagnostics).
