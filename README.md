<p align="center"><img src="icon.png" alt="Plinth" width="96" height="96"></p>

# Plinth for Rhino and Grasshopper

Send your Rhino model to Plinth and keep working there. Open source, MIT licensed.

> **Status: pre-alpha scaffold (0.1.0-alpha).** The package builds and installs, but it does not send anything yet. The `PlinthSend` command and a Grasshopper Send component are next.

## Planned

- `PlinthSend`: export the selected objects, show exactly what will leave your machine, sign in to Plinth, and open the result in your browser.
- A Grasshopper component that does the same from a definition.
- Plinth sign-in is run at the time you use it. No credential is stored in the package. The plugin has no telemetry.

## Works with MCP4Rhino

This plugin complements [MCP4Rhino](https://github.com/isque03/mcp4rhino); it does not replace it. See [docs/WORKS_WITH_MCP4RHINO.md](docs/WORKS_WITH_MCP4RHINO.md).

## Install

Not published yet. Alpha builds will appear under [Releases](https://github.com/Plinth-CAD/plinthcad-rhino/releases) as GitHub prereleases. In Rhino 8, run `PackageManager`, search **PlinthForRhino**, then restart Rhino.

## Develop

CI builds everything; no local .NET SDK is required to contribute docs or scripts. See [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/PUBLISHING.md](docs/PUBLISHING.md).

## License

[MIT](LICENSE).
