# Playnite Library Manager

A Generic plugin for [Playnite](https://playnite.link/) that adds web-game management and archive-extraction helpers to your library.

## Features

- Add and manage web games in the Playnite library.
- Open a game's download website and installation folder.
- Set or repair a game's executable and change its installation location.
- Uninstall a web game while keeping or deleting its files, or remove its library entry.
- Manage archive extractors and choose default extractors, including per-extension settings.
- Monitor configured downloads and prompt for automatic extraction when the archive is ready.
- Configure extraction destination, archive deletion, and folder-opening behavior.

## Requirements

- Windows
- Playnite
- Visual Studio with .NET Framework 4.6.2 targeting support
- Playnite SDK 6.20.0 (restored through NuGet)

## Build from source

1. Clone or download this repository.
2. Open `PlayniteLibraryManager.slnx` or `PlayniteLibraryManager.csproj` in Visual Studio.
3. Restore the NuGet package listed in `packages.config`.
4. Build the project in the desired configuration.
5. The build output is created under `bin\Debug\` or `bin\Release\`.

The plugin manifest is `extension.yaml`. A distributable Playnite extension package still needs to be assembled from the build output before release.

## Feedback and issues

Please use the GitHub Issues page to report bugs or suggest improvements.

## Current status

This repository contains the plugin source code. Releases and Playnite add-on catalogue availability may be added separately.
