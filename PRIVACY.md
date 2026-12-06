# Privacy

aiodk reads information about your own device and shows it to you. That's all it does with it.

## Network calls

aiodk sends nothing on its own: no background requests, no update check, no telemetry. The only network traffic comes from the **Network tools**, and only when you press Start on one of them.

| Tool | Contacts | What is sent | When |
| --- | --- | --- | --- |
| Speed test | `speed.cloudflare.com` (`/__down`, `/__up`) | HTTPS requests with a generic `aiodk/<version>` user agent; random filler data for the upload test. Cloudflare sees your IP address, as with any website. A test can transfer several hundred MB on a fast line. | Only when you press **Start test** |
| Ping, Traceroute | The host you enter (and, for traceroute, the routers on the way) | ICMP echo requests with 32 bytes of zeros | Only when you press **Start** |
| DNS lookup | Your computer's configured DNS servers | A name or reverse-address query for what you entered | Only when you press **Start** |
| Port check | The host and port you enter | A TCP connection attempt, closed right away; no data | Only when you press **Start** |

The speed test shows your public IP and Cloudflare location from Cloudflare's own response headers; aiodk doesn't call any IP or geolocation service. Results are not saved or sent anywhere.

The **Adapters** page and everything outside Network tools read local information only. The links on the Home page open in your browser; aiodk itself doesn't fetch them.

Planned for a later version: an **update check** against GitHub Releases (`api.github.com/repos/kochetovmike/aiodk/releases/latest`). It will be **off by default**. This file will be updated when it ships.

## Website web tools

The aiodk website has two browser tools, [Speed test & diagnostics](https://kochetovmike.github.io/aiodk/web/speedtest/) and [PDF & formatting](https://kochetovmike.github.io/aiodk/web/pdf-tools/). They follow the same rule as the app:

- **Speed test & diagnostics** contacts `speed.cloudflare.com` only when you press **Start** or **Look up**, and Cloudflare's resolver `cloudflare-dns.com` only when you run a DNS lookup. Your IP and approximate location come from Cloudflare's response headers; no geolocation service is used.
- **PDF & formatting** works entirely in your browser. Files and text are never uploaded. Its libraries are served from the aiodk site itself, not from a third-party CDN.
- No analytics, cookies or trackers. The pages only remember which operating system tab you picked for the network commands (in your browser's local storage).
- The site is hosted on GitHub Pages, so GitHub sees requests for the pages like for any website.

## Telemetry

None. No analytics, no crash reporting, no usage statistics.

## Files aiodk writes

| File | Contents |
| --- | --- |
| `settings.json` | Theme and language. The portable exe stores it next to `aiodk.exe` (or in `%APPDATA%\aiodk\` if that folder is read-only); the installed app always uses `%APPDATA%\aiodk\`. |
| Exported reports | Only where you save them. They contain hardware details such as disk serial numbers and machine name; review them before sharing. |

Exported reports are never uploaded. If you attach one to a bug report, you choose what to share.
