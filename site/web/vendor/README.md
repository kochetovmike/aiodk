# Vendored libraries for the web tools

Copies of the published files, served from this site so the PDF & formatting page loads nothing from third-party CDNs. Same versions as OneTabTools. Don't edit them; to update, download the new version from the same URL, update this table and `THIRD-PARTY-LICENSES.txt`, and test every tool on the page.

| File | Library | Source | SHA-256 |
|---|---|---|---|
| `pdf-lib.min.js` | pdf-lib 1.17.1 (MIT) | https://cdn.jsdelivr.net/npm/pdf-lib@1.17.1/dist/pdf-lib.min.js | `0f9a5cad07941f0826586c94e089d89b918c46e5c17cf2d5a3c6f666e3bc694f` |
| `jszip.min.js` | JSZip 3.10.1 (MIT or GPLv3; used under MIT) | https://cdn.jsdelivr.net/npm/jszip@3.10.1/dist/jszip.min.js | `acc7e41455a80765b5fd9c7ee1b8078a6d160bbbca455aeae854de65c947d59e` |
| `js-yaml.min.js` | js-yaml 4.1.0 (MIT) | https://cdn.jsdelivr.net/npm/js-yaml@4.1.0/dist/js-yaml.min.js | `45dc3dd03dc07a06705a2c2989b8c7f709013f04bd5386e3279d4e447f07ebd7` |
| `marked.min.js` | marked 9.1.6 (MIT) | https://cdn.jsdelivr.net/npm/marked@9.1.6/marked.min.js | `6002af63485b043fa60ddaba1b34363b98d2a8b2c63b607004f3a2405a8a053a` |
| `qrcode.min.js` | QRCode.js 1.0.0 (MIT) | https://cdnjs.cloudflare.com/ajax/libs/qrcodejs/1.0.0/qrcode.min.js | `c541ef06327885a8415bca8df6071e14189b4855336def4f36db54bde8484f36` |
| `smol-toml.esm.js` | smol-toml 1.3.4 (BSD-3-Clause), single-file ES module bundled by jsDelivr | https://cdn.jsdelivr.net/npm/smol-toml@1.3.4/+esm | `17e115be2c862d9710a22dbe7c6c4e37c1d27e97e21f5a7a419eda816f786327` |

Check with `sha256sum site/web/vendor/*.js`.
