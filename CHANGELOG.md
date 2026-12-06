# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/), versions follow [Semantic Versioning](https://semver.org/), and entries are generated from [Conventional Commits](https://www.conventionalcommits.org/) with [git-cliff](https://git-cliff.org/).

## [0.1.0] - Unreleased

First draft: a read-only Windows app.

### Features

- Dashboard with live CPU, memory, battery and uptime, plus a summary of every report.
- Battery, CPU, GPU, memory, disk inventory, drive health (SMART), USB port and network port reports.
- Export of each report, or a full system report, as JSON or self-contained HTML.
- JSON Schemas for every report in `schemas/`.
- Dark and light themes; English, German and Russian UI with live switching.
- Portable mode: settings stored next to the executable.
