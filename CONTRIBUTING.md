# Contributing

Thanks for helping. Please open a pull request against `main`.

- Put logic that needs tests in `src/PlinthRhino.Logic` (no RhinoCommon). The `PlinthRhino` host project stays thin.
- CI runs on Windows and macOS and enforces at least 90% line coverage on `PlinthRhino.Logic`.
- Locally, with the .NET 8 SDK: `bash scripts/test-coverage.sh` (macOS/Linux) or `./scripts/test-coverage.ps1` (Windows), and `python3 -m unittest discover -s tests/release`.
- Never run `yak push` from a workstation. Releases go through the manual **Publish** workflow ([docs/PUBLISHING.md](docs/PUBLISHING.md)).
- Do not commit secrets, tokens, or personal data.

Bugs and ideas: [GitHub Issues](https://github.com/Plinth-CAD/plinthcad-rhino/issues).
