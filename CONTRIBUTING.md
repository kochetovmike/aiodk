# Contributing to aiodk

Thanks for helping. These rules are enforced by GitHub settings on `main`, not just written down.

## Authorship and AI

- **A human is the author and committer of every commit**, and a human reviews every change before it merges. Agents never push to the repo or merge pull requests.
- AI tools may be credited with a `Co-authored-by:` trailer in the commit message.
- Commits must be **signed** (SSH or GPG) so GitHub shows them as Verified.
- The pull request template has an "AI helped write this change" box. It's a disclosure, not a penalty.

## Branches

`main` is protected and always releasable. Work on short-lived branches named `type/short-description`, optionally with an issue number: `feat/battery-report`, `fix/42-usb-speed-crash`.

| Prefix | For |
| --- | --- |
| `feat/` | A new feature or tool |
| `fix/` | A bug fix |
| `docs/` | Documentation only |
| `refactor/` | Code change with no behaviour change |
| `perf/` | Performance or memory improvement |
| `test/` | Tests only |
| `ci/` | Workflows and build pipeline |
| `chore/` | Dependencies, tooling, housekeeping |

## Commits and pull requests

- Commit messages and PR titles follow [Conventional Commits](https://www.conventionalcommits.org/): `feat(battery): show cycle count`, `fix(flash): re-check disk serial before write`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer.
- Pull requests are **squash-merged**, so the PR title becomes the commit on `main`.
- The ruleset on `main` requires a pull request, passing CI on Windows, macOS and Linux, signed commits, linear history, and no force pushes or deletions.
- Changes to `src/Aiodk.Core/Safety/` and the Flash, Format and Cleanup code need review from a code owner (see `.github/CODEOWNERS`).

## Building and testing

```sh
dotnet build Aiodk.sln
dotnet test --solution Aiodk.sln
dotnet format Aiodk.sln --verify-no-changes
```

On macOS and Linux, build and test the cross-platform projects only (`tests/Aiodk.Core.Tests`). The Windows backend needs Windows.

Hardware differs wildly. If a report looks wrong on your machine, export it as JSON and attach it to a [hardware report issue](https://github.com/kochetovmike/aiodk/issues/new?template=hardware-report.yml); it can become a test fixture in `tests/fixtures/`.

## Ground rules for code

- **No network calls**, except the opt-in update check. A PR that adds one must also update [PRIVACY.md](PRIVACY.md).
- The UI talks only to `Aiodk.Core` interfaces, never to OS APIs.
- Anything that writes to a disk goes through the safety layer and is tested against virtual disks only, never real hardware.
- Views use theme tokens, never raw colours. Every user-visible string goes into all three `.resx` files (EN, DE, RU).

## Releases

1. Open a `chore/release-vX.Y.Z` branch, run [git-cliff](https://git-cliff.org/) (`git cliff --tag vX.Y.Z -o CHANGELOG.md`), bump `<Version>` in `Directory.Build.props`, and merge it by pull request.
2. Create a signed tag on `main`: `git tag -s vX.Y.Z -m vX.Y.Z` and push it.
3. `release.yml` builds, attests, and uploads to a **draft** GitHub Release.
4. A maintainer checks the notes and assets, then publishes. Betas (`vX.Y.Z-beta.N`) are published as pre-releases.
