#!/usr/bin/env python3
"""Generate the Rigvet website from site/index.template.html and a GitHub release.

Used by .github/workflows/pages.yml. Standard library only.

    python site/build.py                       # latest published release from the GitHub API
    python site/build.py --tag v0.2.1          # a specific published release
    python site/build.py --release-json r.json [--sums-file SHA256SUMS]   # offline (tests, previews)
    python site/build.py --no-release          # the "no release published yet" page

The template uses {{NAME}} placeholders (HTML-escaped on output) and conditional blocks:
    <!-- if:name --> ... <!-- else:name --> ... <!-- end:name -->
Flags: release, portable, portable_sha, setup, setup_sha, sums.
"""

from __future__ import annotations

import argparse
import datetime as dt
import html
import json
import os
import re
import shutil
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

SITE_DIR = Path(__file__).resolve().parent
TEMPLATE = SITE_DIR / "index.template.html"
# Files in site/ that are build inputs, not part of the published site.
NOT_PUBLISHED = {"build.py", "index.template.html", "README.md", "__pycache__"}

PORTABLE_SUFFIX = "-win-x64-portable.exe"
SETUP_SUFFIX = "-win-x64-setup.exe"
SUMS_NAME = "SHA256SUMS"

BLOCK = re.compile(r"<!-- if:(\w+) -->(.*?)(?:<!-- else:\1 -->(.*?))?<!-- end:\1 -->", re.DOTALL)
PLACEHOLDER = re.compile(r"\{\{([A-Z0-9_]+)\}\}")


class NoRelease(Exception):
    """The repository has no published release (GitHub answered 404)."""


def http_get(url: str, *, accept: str = "application/vnd.github+json", attempts: int = 3) -> bytes:
    headers = {"Accept": accept, "User-Agent": "rigvet-site-build"}
    token = os.environ.get("GITHUB_TOKEN") or os.environ.get("GH_TOKEN")
    if token and url.startswith("https://api.github.com/"):
        headers["Authorization"] = f"Bearer {token}"
    for attempt in range(1, attempts + 1):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=headers), timeout=30) as resp:
                return resp.read()
        except urllib.error.HTTPError as e:
            if e.code == 404:
                raise NoRelease(url) from e
            if attempt == attempts or e.code < 500:
                raise
        except urllib.error.URLError:
            if attempt == attempts:
                raise
        time.sleep(2 * attempt)
    raise AssertionError("unreachable")


def fetch_release(repo: str, tag: str | None) -> dict | None:
    """Latest published release (None if there is none), or the given tag (error if missing)."""
    if tag:
        rel = json.loads(http_get(f"https://api.github.com/repos/{repo}/releases/tags/{tag}"))
    else:
        try:
            rel = json.loads(http_get(f"https://api.github.com/repos/{repo}/releases/latest"))
        except NoRelease:
            return None
    if rel.get("draft"):
        raise SystemExit(f"Release {rel.get('tag_name')} is a draft; publish it first.")
    return rel


def parse_sums(text: str) -> dict[str, str]:
    sums = {}
    for line in text.splitlines():
        parts = line.strip().split()
        if len(parts) == 2 and re.fullmatch(r"[0-9a-fA-F]{64}", parts[0]):
            sums[parts[1].lstrip("*")] = parts[0].lower()
    return sums


def find_asset(rel: dict, suffix: str) -> dict | None:
    return next((a for a in rel.get("assets", []) if a.get("name", "").endswith(suffix)), None)


def fmt_size(size: int | None) -> str:
    return f"{size / 1048576:.1f} MB" if size else ""


def build_context(rel: dict | None, sums: dict[str, str], repo: str) -> tuple[dict[str, str], dict[str, bool]]:
    now = dt.datetime.now(dt.timezone.utc)
    values = {"BUILT_AT": now.strftime("%Y-%m-%d %H:%M UTC")}
    flags = {k: False for k in ("release", "portable", "portable_sha", "setup", "setup_sha", "sums")}
    if rel is None:
        return values, flags

    tag = rel["tag_name"]
    flags["release"] = True
    values.update(
        TAG=tag,
        VERSION=tag.removeprefix("v"),
        RELEASE_URL=rel.get("html_url") or f"https://github.com/{repo}/releases/tag/{tag}",
        RELEASE_DATE=(rel.get("published_at") or rel.get("created_at") or "")[:10],
        SOURCE_URL=f"https://github.com/{repo}/tree/{tag}",
    )
    for key, suffix in (("PORTABLE", PORTABLE_SUFFIX), ("SETUP", SETUP_SUFFIX)):
        asset = find_asset(rel, suffix)
        if asset:
            flag = key.lower()
            flags[flag] = True
            values[f"{key}_NAME"] = asset["name"]
            values[f"{key}_URL"] = asset["browser_download_url"]
            values[f"{key}_SIZE"] = fmt_size(asset.get("size"))
            if asset["name"] in sums:
                flags[f"{flag}_sha"] = True
                values[f"{key}_SHA256"] = sums[asset["name"]]
    sums_asset = find_asset(rel, SUMS_NAME)
    if sums_asset:
        flags["sums"] = True
        values["SUMS_URL"] = sums_asset["browser_download_url"]
    return values, flags


def render(template: str, values: dict[str, str], flags: dict[str, bool]) -> str:
    def block(m: re.Match) -> str:
        name = m.group(1)
        if name not in flags:
            raise SystemExit(f"Unknown template flag: {name}")
        return m.group(2) if flags[name] else (m.group(3) or "")

    out = template
    while True:
        new = BLOCK.sub(block, out)
        if new == out:
            break
        out = new
    if "<!-- if:" in out or "<!-- else:" in out or "<!-- end:" in out:
        raise SystemExit("Unbalanced <!-- if/else/end --> block in the template.")

    def placeholder(m: re.Match) -> str:
        key = m.group(1)
        if key not in values:
            raise SystemExit(f"Template placeholder {{{{{key}}}}} has no value (is it outside its if-block?).")
        return html.escape(values[key], quote=True)

    return PLACEHOLDER.sub(placeholder, out)


def write_site(out_dir: Path, page: str) -> None:
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True)
    for item in SITE_DIR.iterdir():
        if item.name in NOT_PUBLISHED:
            continue
        if item.is_dir():
            shutil.copytree(item, out_dir / item.name)
        else:
            shutil.copy2(item, out_dir / item.name)
    (out_dir / "index.html").write_text(page, encoding="utf-8", newline="\n")
    (out_dir / ".nojekyll").write_text("", encoding="utf-8")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default="_site", help="output directory (default: _site)")
    ap.add_argument("--repo", default=os.environ.get("GITHUB_REPOSITORY", "kochetovmike/rigvet"))
    ap.add_argument("--tag", default=None, help="build for this published release instead of the latest")
    ap.add_argument("--release-json", type=Path, help="offline: release object as returned by the GitHub API")
    ap.add_argument("--sums-file", type=Path, help="offline: SHA256SUMS contents to show hashes")
    ap.add_argument("--no-release", action="store_true", help="build the 'no release published yet' page")
    args = ap.parse_args()

    sums: dict[str, str] = {}
    if args.no_release:
        rel = None
    elif args.release_json:
        rel = json.loads(args.release_json.read_text(encoding="utf-8"))
    else:
        rel = fetch_release(args.repo, args.tag or None)

    if args.sums_file:
        sums = parse_sums(args.sums_file.read_text(encoding="utf-8"))
    elif rel is not None and not args.release_json:
        sums_asset = find_asset(rel, SUMS_NAME)
        if sums_asset:
            try:
                sums = parse_sums(http_get(sums_asset["browser_download_url"], accept="*/*").decode("utf-8", "replace"))
            except Exception as e:  # hashes are a bonus; the page still works without them
                print(f"warning: could not read {SUMS_NAME}: {e}", file=sys.stderr)

    values, flags = build_context(rel, sums, args.repo)
    page = render(TEMPLATE.read_text(encoding="utf-8"), values, flags)
    write_site(Path(args.out), page)

    summary = f"Built site for {values.get('TAG', 'no published release')} -> {args.out}/index.html"
    print(summary)
    print("  " + ", ".join(f"{k}={'yes' if v else 'no'}" for k, v in flags.items()))
    if os.environ.get("GITHUB_OUTPUT"):
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as f:
            f.write(f"tag={values.get('TAG', '')}\n")
    if os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
            f.write(f"### Website\n\n{summary}\n\n" + "\n".join(f"- {k}: {'yes' if v else 'no'}" for k, v in flags.items()) + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
