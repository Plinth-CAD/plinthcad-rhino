<p align="center"><img src="icon.png" alt="Plinth" width="96" height="96"></p>

# Plinth for Rhino and Grasshopper

Send your Rhino model to Plinth and keep working there. Open source, MIT licensed.

> **Status: pre-alpha (0.1.0-alpha).** `PlinthSend` is implemented and tested against a local Plinth stack; it has not yet been run inside Rhino on Windows or macOS. A Grasshopper Send component is included but also untested in Grasshopper.

## What it does

- `PlinthSend`: export the selected objects, show exactly what will leave your machine, sign in to Plinth, and open the result in your browser.
- A **Plinth Send** Grasshopper component (Params > Util) that sends its geometry input when a toggle turns true.
- Sign-in happens in your browser each time you send (OAuth with PKCE). The token stays in memory and is never written to disk; no credential is stored in the package. The plugin has no telemetry.
- Set `PLINTH_URL` to point at another Plinth server (https, or http on this machine) for testing.

## Works with MCP4Rhino

This plugin complements [MCP4Rhino](https://github.com/isque03/mcp4rhino); it does not replace it. See [docs/WORKS_WITH_MCP4RHINO.md](docs/WORKS_WITH_MCP4RHINO.md).

## Install

Not published yet. Alpha builds will appear under [Releases](https://github.com/Plinth-CAD/plinthcad-rhino/releases) as GitHub prereleases. In Rhino 8, run `PackageManager`, search **PlinthForRhino**, then restart Rhino.

## Develop

CI builds everything; no local .NET SDK is required to contribute docs or scripts. Manual test plan: [docs/TESTING.md](docs/TESTING.md). See [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/PUBLISHING.md](docs/PUBLISHING.md).

## License

[MIT](LICENSE).
