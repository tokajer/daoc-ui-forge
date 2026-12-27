# Shipping and updating

The application is packaged and updated with [Velopack](https://velopack.io): a
setup/exe on Windows, an AppImage on Linux.

> **`vpk pack` packs `publish/`, and `dotnet build` never writes there.** Build
> fills `src/DaocUiForge.App/bin/`; only `dotnet publish -o publish` fills
> `publish/`. Skip it and the AppImage is rebuilt happily from whatever was in
> that folder last time — a fresh timestamp on a stale binary, which looks
> exactly like a change that did not take effect. Always run both commands of
> the block below, in that order.
>
> `vpk` also refuses to pack a version that is already in `Releases/`
> ("There is a release in channel linux which is equal or greater to the current
> version"). Either raise `<Version>` in `Directory.Build.props` or empty
> `Releases/` first — nothing in there is tracked, and one pack rebuilds it.
>
> **To try a change out, neither is needed**: `vpk pack -o <DIR>` writes the
> AppImage somewhere else, so the release feed in `Releases/` stays as it is and
> the version question never comes up. Only a release that is actually going out
> belongs in `Releases/`.

## Just seeing a change

Packaging is for shipping. To look at a change in the application, skip both
commands:

```bash
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$HOME/.dotnet:$PATH
dotnet run --project src/DaocUiForge.App
```

## One-off preparation

1. Install the Velopack tool:
   ```bash
   dotnet tool install -g vpk
   ```
2. Set the feed source: in `src/DaocUiForge.App/UpdateService.cs`, point the
   constant `RepoUrl` at the GitHub repository, e.g.
   `https://github.com/YOUR_USER/daoc-ui-forge`.

## Windows

```bash
dotnet publish src/DaocUiForge.App -c Release -r win-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiForge \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiForge.exe \
  --icon src/DaocUiForge.App/Assets/logo.ico
```

Produces, in the `Releases/` folder: a setup, a full and a delta package, plus
`RELEASES` (the feed file).

## Linux

```bash
dotnet publish src/DaocUiForge.App -c Release -r linux-x64 --self-contained -o publish
vpk pack \
  --packId DaocUiForge \
  --packVersion 0.1.0 \
  --packDir publish \
  --mainExe DaocUiForge \
  --icon src/DaocUiForge.App/Assets/logo.png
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
