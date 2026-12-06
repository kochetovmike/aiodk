# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/), versions follow [Semantic Versioning](https://semver.org/), and entries are generated from [Conventional Commits](https://www.conventionalcommits.org/) with [git-cliff](https://git-cliff.org/).

## [0.2.8] - 2026-12-06

AIODK web tools on the website, and Claude Code skills for releases.

### Downloads

- Installer: [aiodk-0.2.8-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.8/aiodk-0.2.8-win-x64-setup.exe)
- Portable: [aiodk-0.2.8-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.8/aiodk-0.2.8-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.8/SHA256SUMS)

### Features

- **Website: AIODK web tools**, an expandable sidebar section and a section on the home page, with two pages in the aiodk look:
  - **Speed test & diagnostics**: download, upload, ping and jitter against Cloudflare (same method as the app), your public IP, network and approximate location from Cloudflare's reply, DNS lookup over HTTPS (A, AAAA, CNAME, MX, TXT, NS, SOA, CAA, reverse PTR), and copy-ready network commands for Windows, macOS and Linux. Nothing is sent until you press a button; no geolocation services.
  - **PDF & formatting**: merge and split PDFs (ZIP download), JSON/YAML/TOML and CSV/JSON/Markdown-table conversion, Markdown to HTML with a sandboxed preview, Base64 (text and files, URL-safe option), URL encoding, HTML/XML/regex/SQL/JSON escaping, Unix timestamps, random keys without modulo bias, lorem ipsum and QR codes. Everything runs in the browser; libraries are served from the site, not a CDN.

### Documentation

- **Release skills:** `/release` now covers the whole flow with commands that work on this setup (unsigned commits and annotated tags when no signing key is configured, PR links instead of the GitHub CLI), `/ship` tags `main` after the release PR is merged and recovers from a wrong tag, and `/release-status` shows where a release stands.
- **PRIVACY.md:** what the website's web tools contact, and when.

## [0.2.7] - 2026-12-06

Home page, network tools and a network speed test.

### Downloads

- Installer: [aiodk-0.2.7-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.7/aiodk-0.2.7-win-x64-setup.exe)
- Portable: [aiodk-0.2.7-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.7/aiodk-0.2.7-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.7/SHA256SUMS)

### Features

- **Home:** a new start page above the sidebar sections. It describes aiodk, shows the feature tree (each tool opens from it) and an About section with links to the website, the author's site, the source and the privacy notes.
- **First launch:** always dark theme and English, whatever the OS language. Both can be changed in Settings as before.
- **Network tools:** Speed test (download, upload, ping and jitter against speed.cloudflare.com, the same method as netspeedtest), Ping, Traceroute, DNS lookup, Port check and Adapters (addresses, gateways, DNS servers and link speed). None of them need admin rights. They send traffic only when you press Start.
- **Self-test:** offline network checks (adapters, loopback ping and port check, `localhost` lookup, HTTP client) so trimming bugs in the network code show up in CI.
- **Website:** a short bullet list of what aiodk does, an About section and a link to the author's site.

### Documentation

- **Privacy:** the rule is now "no network calls on its own". PRIVACY.md lists every call each network tool makes.

## [0.2.6] - 2026-12-06

Tool sections for storage, network and drivers, a website that matches the app, and a release-branch workflow.

### Downloads

- Installer: [aiodk-0.2.6-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.6/aiodk-0.2.6-win-x64-setup.exe)
- Portable: [aiodk-0.2.6-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.6/aiodk-0.2.6-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.6/SHA256SUMS)

### Features

- **Sidebar:** the Tools section is now **Storage tools** (Benchmark, Format, Flash image, Clean up computer, Clean up drives). New sections: **Network tools**, marked "in progress" (Adapters & Wi-Fi, Connection test), and **Driver tools**, marked "TBD" (Driver search & updates). All tool pages use the same layout and are informational for now.
- **Website:** the same plain look as the app: neutral greys, violet as the only accent, 2 px corners, tighter spacing, and a sidebar caption like the app's section headers. The feature tree shows Diagnostics plus the three tool sections with their status.

### Documentation

- **Release branches:** each release gets a `release/X.Y.Z` branch from `main`, work branches from it, and the release branch is merged into `main` when it ships. This is guidance in CONTRIBUTING.md, README and CLAUDE.md; the only hard requirement for merging is passing CI. Claude Code skills `/work-branch` and `/release` in `.claude/skills/` follow it.

## [0.2.5] - 2026-12-06

Diagnostics and Tools sections in the sidebar, and a plainer look.

### Downloads

- Installer: [aiodk-0.2.5-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.5/aiodk-0.2.5-win-x64-setup.exe)
- Portable: [aiodk-0.2.5-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.5/aiodk-0.2.5-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.5/SHA256SUMS)

### Features

- **Sidebar sections:** the sidebar now has two collapsible sections. **Diagnostics** holds the read-only pages (Dashboard, Battery, CPU, GPU, Memory, Storage, Ports). **Tools** has one page per planned tool: Benchmark, Format, Flash image, Clean up computer and Clean up drives. Every tool page uses the same layout (what it does, status, risk, admin rights, what it works on, safety rules). The tools are not available yet; they ship after the safety layer passes its tests.
- **Plainer look:** neutral dark greys with white text (white with black text in light mode); violet stays the only accent. Corners are 2 px instead of 6–10 px, and spacing is tighter.

### Fixes

- Dashboard usage bars no longer overflow narrow tiles.

## [0.2.4] - 2026-12-06

App icon and a calmer website.

### Downloads

- Installer: [aiodk-0.2.4-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.4/aiodk-0.2.4-win-x64-setup.exe)
- Portable: [aiodk-0.2.4-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.4/aiodk-0.2.4-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.4/SHA256SUMS)

### Features

- **App icon:** the aiodk mark from the website is now the icon of the exe, the app window and taskbar, the installer, and the Programs list entry. `packaging/icon/make_icon.py` regenerates it.
- **App navigation:** pages are now in a vertical sidebar on the left (with the app icon and name); the language and theme switches sit in a slim header above the page.
- **Website:** a matching vertical side navigation (a top bar on phones). The page is simpler and less busy. No app mock-up or limits section; the download widget (installer and portable, refreshed from each release) is the centre of the page, and checksums sit behind "Verify your download".

## [0.2.3] - 2026-12-06

Fixes the published app showing "Couldn't read this data" on almost every page.

### Downloads

- Installer: [aiodk-0.2.3-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.3/aiodk-0.2.3-win-x64-setup.exe)
- Portable: [aiodk-0.2.3-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.3/aiodk-0.2.3-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.3/SHA256SUMS)

### Bug fixes

- **All Windows reports failed in the published exe** (portable and installed, with or without admin): trimming silently dropped the CIM/WMI library (`Microsoft.Management.Infrastructure`), because its DLLs have lowercase file names. Those two assemblies are now kept untrimmed. Debug builds were never affected, which is why tests missed it.

### Tests

- New `aiodk.exe --self-test <file>` mode runs every probe without opening a window. CI and the release workflow now run it against the published exe and fail if any probe errors.

## [0.2.2] - 2026-12-06

Website generated from the latest release. The app is unchanged from 0.2.0.

### Downloads

- Installer: [aiodk-0.2.2-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.2/aiodk-0.2.2-win-x64-setup.exe)
- Portable: [aiodk-0.2.2-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.2/aiodk-0.2.2-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.2/SHA256SUMS)

### Features

- **Website:** generated from the latest published release at deploy time. The version, release date, download links, file sizes and SHA-256 hashes are baked into the page, so it makes no API calls in the visitor's browser. The site always deploys; with no published release it shows a "no release yet" page.
- **Pages workflow:** runs on release changes, on `site/` changes, daily, and manually (optionally for a specific tag). Release events re-run it on `main`, so deploys never need a tag rule on the `github-pages` environment.

## [0.2.1] - 2026-12-06

Release pipeline fixes. The app itself is unchanged from 0.2.0.

### Downloads

- Installer: [aiodk-0.2.1-win-x64-setup.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.1/aiodk-0.2.1-win-x64-setup.exe)
- Portable: [aiodk-0.2.1-win-x64-portable.exe](https://github.com/kochetovmike/aiodk/releases/download/v0.2.1/aiodk-0.2.1-win-x64-portable.exe)
- Checksums: [SHA256SUMS](https://github.com/kochetovmike/aiodk/releases/download/v0.2.1/SHA256SUMS)

### Bug fixes

- **CI and release:** check out the repository with plain git, because `actions/checkout` can't fetch SHA-256 repositories.
- **Release:** `SHA256SUMS` no longer tries to hash itself while being written.
- **Release:** the run summary now links the draft release and reminds you to publish it. Download links stay 404 until then. This is why the v0.2.0 files weren't public.

### Features

- **Website:** `site/` is deployed to GitHub Pages (https://kochetovmike.github.io/aiodk/) from the latest published release, automatically when a release is published.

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
