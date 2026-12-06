# aiodk: All-in-One Device Kit

[![Latest release](https://img.shields.io/github/v/release/kochetovmike/aiodk?include_prereleases&label=release)](https://github.com/kochetovmike/aiodk/releases/latest)
[![CI](https://github.com/kochetovmike/aiodk/actions/workflows/ci.yml/badge.svg)](https://github.com/kochetovmike/aiodk/actions/workflows/ci.yml)

One set of utilities to rule them all. Check your battery, CPU, GPU, memory, disks, drive health, USB and network ports in one light, portable app.

**[⬇ Download the latest release](https://github.com/kochetovmike/aiodk/releases/latest)**

> **Status: v0.1 draft.** Windows only, read-only reports. macOS and Linux, and the tools that write to disks (benchmark, format, flash, cleanup), are planned for later milestones.

## No telemetry

aiodk makes **no network calls**. It never uploads anything. Reports are exported only to files you choose. The only planned network feature is an update check against GitHub Releases, and it will be off by default. See [PRIVACY.md](PRIVACY.md).

## What's in v0.1

| Page | What it shows |
| --- | --- |
| Dashboard | Live CPU load, memory, battery, uptime; summary of every report; export a full system report |
| Battery | Design vs full-charge capacity (wear), cycle count, chemistry, charge state |
| CPU | Model, cores/threads, clocks, cache, load and performance vs base clock |
| GPU report | Adapters, VRAM, driver version and date, load, recent driver resets |
| Memory | Total/available, each module's size, speed, type and part number |
| Storage | Disks, partitions and volumes; drive health (SMART) |
| Ports | USB devices with negotiated link speed; open TCP/UDP ports with owning process |

Every report can be exported as JSON (validated by the schemas in [`schemas/`](schemas/)) or as a self-contained HTML page.

The UI comes in English, German and Russian, with a dark theme by default and a light theme one click away.

### Known limits

- **SMART** needs the app to run as administrator. Drives behind USB adapters often block SMART; aiodk then says so instead of showing a fake "OK". If `smartctl` ([smartmontools](https://www.smartmontools.org/)) is installed, aiodk uses it for richer data.
- **Cable speed can't be read by any OS.** aiodk shows each USB device's negotiated link speed and flags devices that linked slower than they support.
- **No CPU/GPU temperatures on Windows yet.** Windows has no reliable built-in API for them.

More in [docs/known-limitations.md](docs/known-limitations.md).

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet build Aiodk.sln
dotnet test --solution Aiodk.sln
dotnet run --project src/Aiodk.App
```

Portable single-file Windows build:

```sh
dotnet publish src/Aiodk.App -c Release -r win-x64 -o artifacts/win-x64
```

See [docs/architecture.md](docs/architecture.md) and [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE). Third-party components are listed in [THIRD_PARTY.md](THIRD_PARTY.md).
