# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/), versions follow [Semantic Versioning](https://semver.org/), and entries are generated from [Conventional Commits](https://www.conventionalcommits.org/) with [git-cliff](https://git-cliff.org/).

## [0.2.0] - 2026-12-06

Windows packages: an installer and a portable exe.

### Downloads

- Installer: [aiodk-0.2.0-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.0/aiodk-0.2.0-win-x64-setup.exe)
- Portable: [aiodk-0.2.0-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.0/aiodk-0.2.0-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.0/SHA256SUMS)

### Features

- **Windows installer** (Inno Setup): shows the MIT license, installs per user without admin rights (an all-users install is offered), adds a Start menu entry and optional desktop shortcut, and uninstalls cleanly. English, German and Russian setup wizard.
- Installed copies keep settings in `%APPDATA%\aiodk`; the portable exe keeps them next to itself.
- The release workflow builds the installer next to the portable exe and includes both in `SHA256SUMS` and the build attestation.

### Changed

- Publisher and copyright are now Michael Kochetov.
- Software rendering keeps memory use around 100 MB (the GPU renderer used about 180 MB).

## [0.1.0] - 2026-12-06

First draft: a read-only Windows app.

### Features

- Dashboard with live CPU, memory, battery and uptime, plus a summary of every report.
- Battery, CPU, GPU, memory, disk inventory, drive health (SMART), USB port and network port reports.
- Export of each report, or a full system report, as JSON or self-contained HTML.
- JSON Schemas for every report in `schemas/`.
- Dark and light themes; English, German and Russian UI with live switching.
- Portable mode: settings stored next to the executable.
