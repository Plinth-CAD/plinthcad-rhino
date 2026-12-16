# CI and publishing (maintainers)

Build runs for pull requests and pushes to `main` and `release/**`:

1. Build and test on Windows and macOS; at least 90% line coverage on `PlinthRhino.Logic`.
2. Validate release contracts (`tests/release`): manifest, project versions and tag must agree.
3. Pack a universal Rhino 8 package on Linux (`scripts/pack-yak.sh`, Yak CLI pinned by SHA256); upload `yak-packages` for 14 days.

Build uses no secrets.

## Versions

SemVer in `manifest.yml`, mirrored in both `.csproj` files (assembly and file versions are numeric, `0.1.0.0` for `0.1.0-alpha`). Tags are annotated and immutable: `vX.Y.Z` or `vX.Y.Z-alpha[.N]`. Stable releases publish from `main`; alphas from `release/X.Y.Z-alpha` as GitHub prereleases. Never reuse a Yak version.

## Publish

```bash
VERSION="$(awk '/^version:/ { print $2; exit }' manifest.yml)"
SHA="$(git rev-parse HEAD)"   # must have a green push Build
git tag -a "v$VERSION" -m "Plinth for Rhino $VERSION"
git push origin "v$VERSION"
gh workflow run publish.yml --ref <branch> -f tag="v$VERSION"
```

Publish checks the branch, versions, annotated tag, ancestry, the exact green push Build artifact, and that the Yak version is new. It then runs `yak push` and creates the GitHub release from the same artifact.

## Secret

`YAK_TOKEN` is a McNeel Yak API token stored only as a secret of the protected **production** environment (Settings, Environments), with a required reviewer. Never a repository secret; never logged or committed.

The package id is `PlinthForRhino`; the Food4Rhino listing is made by hand from the Yak package.
