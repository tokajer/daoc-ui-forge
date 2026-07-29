# Shipping and updating

The application is packaged and updated with [Velopack](https://velopack.io): a
setup/exe on Windows, an AppImage on Linux.

## One-off preparation

1. Install the Velopack tool:
   ```bash
   dotnet tool install -g vpk
   ```
2. Set the feed source: in `src/DaocUiWerkstatt.App/UpdateService.cs`, point the
   constant `RepoUrl` at the GitHub repository, e.g.
   `https://github.com/YOUR_USER/daoc-ui-forge`.

## Windows

```bash
dotnet publish src/DaocUiWerkstatt.App -c Release -r win-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiWerkstatt \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiWerkstatt.exe
```

Produces, in the `Releases/` folder: a setup, a full and a delta package, plus
`RELEASES` (the feed file).

## Linux

```bash
dotnet publish src/DaocUiWerkstatt.App -c Release -r linux-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiWerkstatt \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiWerkstatt
```

Produces an AppImage. Velopack does not manage plain `.deb`/`.rpm` packages;
those would go through the distribution's package manager separately and are not
updated by the built-in update check.

## Publishing

Upload the files from `Releases/` as a GitHub release. On start the running
application checks against that feed through `UpdateService`, downloads an update
in the background and applies it on the next start.

## Version number

Centrally in `Directory.Build.props` (`<Version>`). Pass a matching
`--packVersion` when packing. Convention: [SemVer](https://semver.org).

## Signing (later)

Without a code signature Windows SmartScreen warns during installation. A
certificate is worth it for wider distribution; Velopack can sign while packing
(`--signParams`). Not needed to begin with.

## A note on the target platform

The target framework lives in `Directory.Build.props` (currently `net10.0`).
Moving to a newer one is that single line; the publish commands stay the same.
