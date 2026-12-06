# Privacy

aiodk reads information about your own device and shows it to you. That's all it does with it.

## Network calls

| Call | When | Default |
| --- | --- | --- |
| _(none)_ | aiodk makes no network calls at all. | n/a |

Planned for a later version: an **update check** that asks GitHub Releases (`api.github.com/repos/kochetovmike/aiodk/releases/latest`) whether a newer version exists. It will be **off by default**, and it will be the only network call. This file will be updated when it ships.

## Telemetry

None. No analytics, no crash reporting, no usage statistics.

## Files aiodk writes

| File | Contents |
| --- | --- |
| `settings.json` | Theme and language. The portable exe stores it next to `aiodk.exe` (or in `%APPDATA%\aiodk\` if that folder is read-only); the installed app always uses `%APPDATA%\aiodk\`. |
| Exported reports | Only where you save them. They contain hardware details such as disk serial numbers and machine name; review them before sharing. |

Exported reports are never uploaded. If you attach one to a bug report, you choose what to share.
