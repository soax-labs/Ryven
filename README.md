<p align="center">
  <img src="Images/Ryven_Banner.png" alt="Ryven" width="600">
</p>

<h3 align="center">A better way to launch Roblox.</h3>

<p align="center">
  <a href="https://github.com/soax-labs/Ryven/releases/latest"><img src="https://img.shields.io/github/v/release/soax-labs/Ryven?color=7b1fe6&label=release" alt="Latest release"></a>
  <a href="https://github.com/soax-labs/Ryven/releases"><img src="https://img.shields.io/github/downloads/soax-labs/Ryven/total?color=7b1fe6" alt="Downloads"></a>
  <a href="https://github.com/soax-labs/Ryven/actions"><img src="https://img.shields.io/github/actions/workflow/status/soax-labs/Ryven/ci-release.yml?branch=main&label=builds" alt="Build status"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/soax-labs/Ryven?color=7b1fe6" alt="License"></a>
</p>

---

**Ryven** by **Soax Labs** is a customizable Roblox launcher built around performance, security and user control. It replaces the standard Roblox bootstrapper and gives you control over how Roblox installs, launches and looks.

## Features

- **Connected** offers an optional Discord invite at first launch and from About. Join the server and press Verify in #verify within 30 minutes to unlock member channels. Use /help for commands. See the [bot documentation](DiscordBot/README.md) for hosting details.
- **Orbit** brings a Rust home screen, game shortcuts and a local New Year countdown. Classic menu opens the WPF launcher.
- **Cursor collections** include four bundled designs and 48 picks from [cursors.dev](https://cursors.dev/#browse) with creator credits. The site supplies online previews and downloads. Choose Gothic Cursors, Crosshairs, Hearts or Glow in the library.

- **Instances** opens another Player window, measures CPU and memory, and lets you focus, minimize, restore, arrange or close individual windows. Start with all Players closed. Use Launch new instance for each window or save Multi-instance in Ryven settings for browser launches. Separate windows do not isolate Roblox sign-ins or guarantee simultaneous gameplay. Discord displays one tracked session.
- **Player versions** lets you pin a Windows build from WEAO. Choose Automatic to resume updates. Older builds can miss fixes or stop working.
- **FPS targets** range up to 3,000. A requested target may be ignored by Roblox.
- **Launcher updates** check the installer against GitHub’s SHA-256 digest, including cached downloads. A missing or mismatched digest stops automatic installation.

- **Home** opens Player, Studio and the server browser. Save graphics presets and link a game URL or place ID to start it with your preferred setup.
- **Game shortcuts** apply to online Player launches with a matching place ID. Graphics overrides require Fast Flag management. In-game teleports and opaque share links do not switch presets.
- **Cursor editor** keeps named local imports with color, size, click point and pixel-art controls. Local images stay out of shared configurations.
- **Recovery** keeps the previous changed settings and client flags in the Backups folder.

- **Engine settings:** tune Roblox's graphics and rendering options, or edit Fast Flags directly with the built-in editor.
- **Mods:** custom fonts, mouse cursors, emoji style, the classic character sounds and avatar editor, or drop in your own files.
- **Discord Rich Presence:** show the game you're playing on your Discord profile and let friends join you.
- **Server location:** see which region the server you joined is in.
- **Game history:** quickly rejoin games and servers you've played recently.
- **Custom launch screens:** pick a launch window style and icon, or build your own theme with the editor.
- **Diagnostics** checks the player executable, saved settings, game shortcuts and storage. Repair reinstalls Player after confirmation.

## Download

Grab the latest `Ryven-vX.Y.Z.exe` from the [releases page](https://github.com/soax-labs/Ryven/releases/latest) and run it. The installer walks you through the rest.

- Ryven installs to `%LocalAppData%\Ryven` and doesn't touch an existing Bloxstrap or Corestrap install.
- Releases are unsigned. Verify the download against the SHA-256 hash on GitHub before running it.
- Ryven 1.9 includes the .NET 10 runtime for Windows x64. Framework-dependent developer builds require the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
- Only download Ryven from this repository's releases.

## Building from source

Requires Windows, [Rust and Cargo](https://rustup.rs/) with the MSVC C++ build tools, and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```
git config --global core.longpaths true
git clone --recurse-submodules https://github.com/soax-labs/Ryven
cd Ryven
dotnet build
```

The build output is `Bloxstrap\bin\Debug\net10.0-windows\Ryven.exe`. Tagging a commit `vX.Y.Z` and pushing it makes GitHub Actions build a draft release.

## Is Ryven safe to use?

Ryven only manages how Roblox is installed and launched: it downloads Roblox from Roblox's own servers, applies your settings and mods, and starts the game. It doesn't inject code into the Roblox client.

## Credits

Ryven is a fork of [Corestrap](https://github.com/selvoxel/corestrap) (formerly Bloxstrap), created by pizzaboxer and its contributors, and used under the [MIT license](LICENSE). The interface is built with [WPF UI](https://github.com/lepoco/wpfui).

Ryven is not affiliated with Roblox Corporation or the Corestrap project.
