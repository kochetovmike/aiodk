# aiodk website

A static, dependency-free showcase page for aiodk (`index.html`, `styles.css`, `favicon.svg`). The only network request is a GitHub API call that resolves download links for the latest release; without it, buttons link to the releases page.

Preview by opening `index.html` in a browser, or run `python -m http.server -d site` from the repo root and visit http://localhost:8000. All links are relative, so it can be published as-is with GitHub Pages (from `/site` via a Pages workflow, or on any subpath).
