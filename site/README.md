# Rigvet website

Static, dependency-free site, published at https://kochetovmike.github.io/rigvet/.

- `index.template.html`: the page, with `{{PLACEHOLDERS}}` and `<!-- if:flag -->…<!-- else:flag -->…<!-- end:flag -->` blocks for release data.
- `build.py`: fills the template from a GitHub release (Python 3 standard library only) and writes the finished site to `_site/`. It bakes in the version, date, download links, file sizes and SHA-256 hashes, so the published page makes no API calls.
- `styles.css`, `favicon.svg`: copied as-is.
- `web/`: the **Rigvet web tools**, plain HTML pages copied as-is: `web/speedtest/` (speed test, connection info, DNS over HTTPS, network commands) and `web/pdf-tools/` (PDF merge/split and text/format tools, ported from OneTabTools). Shared controls are in `web/web.css`; third-party libraries are vendored in `web/vendor/` (see its README). The sidebar markup is repeated in `index.template.html` and both pages.

`.github/workflows/pages.yml` builds and deploys it. It uses the template from `main` and the data from the latest published release. It runs when a release is published, edited, unpublished or deleted, when `site/` changes on `main`, daily, and on demand (Actions → Pages → Run workflow, with an optional tag). With no published release it still deploys, and the page says so.

Preview locally:

```sh
python site/build.py --out _site                 # latest published release (GitHub API)
python site/build.py --out _site --tag v0.3.2    # a specific published release
python site/build.py --out _site --no-release    # the "no release yet" page
python site/build.py --out _site --release-json tests/fixtures/site/release.json --sums-file tests/fixtures/site/SHA256SUMS   # offline
python -m http.server -d _site                   # then open http://localhost:8000
```
