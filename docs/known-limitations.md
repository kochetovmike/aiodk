# Known limitations

## Everywhere

- **"GPU health" isn't measurable.** aiodk reports model, VRAM, driver, load, and (on Windows) recent driver resets (Event 4101). The page is called "GPU report" on purpose.
- **Cable speed can't be read.** No OS exposes a USB-C cable's e-marker to apps. aiodk shows each device's negotiated link speed and flags a device that linked slower than it supports (e.g. a 10 Gb/s SSD at 480 Mb/s). A link speed test with a fast SSD is planned.
- **SMART through USB enclosures.** Most USB-to-SATA/NVMe bridges block or mangle SMART commands. aiodk shows "health not available through this adapter" instead of a fake "OK".

## Windows

- **SMART needs admin.** Without it, the Storage page offers to restart as administrator. With `smartctl` installed (or in a `smartmontools/` folder next to `aiodk.exe`), aiodk reads full SMART data; otherwise it falls back to Windows' own reliability counters, which are often empty for wear and temperature.
- **No CPU/GPU temperatures.** Windows has no reliable built-in API (`MSAcpi_ThermalZoneTemperature` is missing or frozen on most machines). Opt-in temperatures via LibreHardwareMonitorLib + PawnIO are planned.
- **Battery details** come from `root\wmi` classes that some laptops don't implement; missing fields show as "not reported".
- **Network ports** owned by other users' processes may not show their process name unless aiodk runs as administrator.
- **Unsigned builds** trigger SmartScreen warnings until code signing is set up.

## Not in v0.1

macOS and Linux backends, disk benchmark and link speed test, format, flash, cache cleanup, the elevated helper, installers, and the update check.
