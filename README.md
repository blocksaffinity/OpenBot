# OpenBot

OpenBot is an open-source Discord bot framework written in C# and built around a modular architecture. The host connects to Discord and provides configuration, logging, module management, extension loading, and slash command routing. Extensions add bot-specific features without putting them in the host itself.

## Features

- **Modules** — Separate shared services into components with registration, startup, and shutdown lifecycles.
- **Extensions** — Load compiled .NET extensions from the runtime data directory.
- **Discord integration** — Share one Discord.Net client across the host and extensions.
- **Slash commands** — Let extensions register Discord application commands with typed parameters and asynchronous handlers.
- **Configuration** — Load and save YAML settings for modules and extensions.
- **Logging** — Write labelled messages to the console and timestamped run logs.
- **Developer API** — Build extensions with contexts, service interfaces, lifecycle hooks, events, configuration, and logging.

## Documentation

- [OpenBot documentation](https://blocksaffinity.com/OpenBot-Documentation/)
- [Documentation source](https://github.com/blocksaffinity/OpenBot-Documentation)
- [Official extensions](https://github.com/blocksaffinity/OpenBot-OfficialExtensions)

The documentation covers installation, runtime configuration, extension development, slash commands, and the official extension collection.

## Built with

- C# and .NET
- [Discord.Net](https://github.com/discord-net/Discord.Net)
- [YamlDotNet](https://github.com/aaubry/YamlDotNet)

## Contributing

Suggestions, bug reports, and contributions are welcome. Open an issue on GitHub to discuss an idea or report a problem.

## License

See [LICENSE](LICENSE) for licensing information.
