# Changelog

## 1.0.0 — 2026-12-29

- Release OpenBot and OpenBot.API as version 1.0.0.
- Added graceful Ctrl+C shutdown, headless operation, nonzero fatal exit status, and stable configuration paths.
- Kept YAML token configuration compatible and added `OPENBOT_DISCORD_TOKEN` override support.
- Added extension API compatibility ranges, isolated collectible load contexts, signature verification, and signing CLI commands.
- Added command authorization callbacks and per-user cooldowns.
- Added configuration validation, schema migration hooks, atomic writes, health checks, metrics, and bounded rotating logs.
- Added the packable OpenBot.API NuGet package metadata and expanded host/API documentation.
