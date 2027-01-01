<div align="center">

<img src="Images/Ryven_Banner.png" width="430" alt="Ryven by Soax Labs">

**A Roblox launcher for Windows with game shortcuts, graphics profiles and custom cursors.**

[![Download for Windows x64](https://img.shields.io/badge/Download%20for%20Windows-x64-8250DF?style=for-the-badge&logo=github&logoColor=white)](https://github.com/soax-labs/Ryven/releases/latest)
[![Join Discord](https://img.shields.io/badge/Join%20Discord-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://ryven-connected.fly.dev/join)

[![Latest release](https://img.shields.io/github/v/release/soax-labs/Ryven?label=stable&color=9568ef)](https://github.com/soax-labs/Ryven/releases/latest)
[![All asset downloads](https://img.shields.io/github/downloads/soax-labs/Ryven/total?label=all%20downloads&color=9575de)](https://github.com/soax-labs/Ryven/tree/download-history)
[![Latest release downloads](https://img.shields.io/github/downloads/soax-labs/Ryven/latest/total?label=latest%20downloads&color=6599ee)](https://github.com/soax-labs/Ryven/tree/download-history)
[![Windows build](https://img.shields.io/github/actions/workflow/status/soax-labs/Ryven/ci-release.yml?branch=main&label=Windows%20build)](https://github.com/soax-labs/Ryven/actions/workflows/ci-release.yml)

<img src="Images/Orbit.png" width="900" alt="Ryven 2.1.0 Orbit home screen with Play Roblox, Studio, Servers and Dashboard">

[Release notes](https://github.com/soax-labs/Ryven/releases) · [Download history](https://github.com/soax-labs/Ryven/tree/download-history) · [Report a bug](https://github.com/soax-labs/Ryven/issues/new?template=bug_report.yaml) · [Contribute](.github/CONTRIBUTING.md)

</div>

## Get started

1. Open the [latest release](https://github.com/soax-labs/Ryven/releases/latest) and download **Ryven-vX.Y.Z.exe** under Assets. The Windows x64 installer includes the .NET runtime.
2. Check the SHA-256 digest against GitHub’s asset details before running the unsigned installer. Ryven installs under `%LocalAppData%\Ryven`.
3. Choose **Play Roblox** to start, or **Dashboard** to configure your games. Discord is optional.

## What’s new in [2.1.0 · Connected](https://github.com/soax-labs/Ryven/releases/tag/v2.1.0)

Join the [Ryven community](https://ryven-connected.fly.dev/join) on first launch or later from **About → Discord**. Press **Verify** in `#verify` within 30 minutes of joining. If you miss the deadline, ask staff in `#quarantine`. Use `/help` for available commands, `/support` for private help or `/bug` to report a problem.

## Explore Ryven

| Area | What you can do |
| --- | --- |
| **Games** | Save shortcuts, browse servers and launch a game with its own graphics profile. |
| **Graphics** | Set an FPS target up to 3,000. Actual frame rates depend on Roblox and your hardware. |
| **Instances** | Track CPU and RAM per window, arrange windows or focus one and minimize the rest. Start with all Players closed. Separate windows share the current sign-in. |
| **Library** | Browse themes, fonts and cursors. Try 52 regular and shift lock designs including 48 from [cursors.dev](https://cursors.dev/#browse), or import your own. |
| **Player versions** | Pin a Windows build from WEAO or choose Automatic. Older builds may lack fixes or stop working. |
| **Diagnostics** | Check the Player installation, settings and shortcuts. Repair reinstalls Player after confirmation. |

<details>
<summary><strong>How downloads are counted</strong></summary>

The [installer report](https://github.com/soax-labs/Ryven/tree/download-history) tracks GitHub’s public Windows executable download counts by release. Repeat downloads and updates count. The badges count all release assets. Neither measure represents unique people or active installations. No launcher tracking code is needed.

</details>

<details>
<summary><strong>Build from source</strong></summary>

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Rust with Cargo](https://rustup.rs/) and MSVC C++ build tools on Windows.

```powershell
git clone --recurse-submodules https://github.com/soax-labs/Ryven
cd Ryven
dotnet build
```

Run `Bloxstrap\bin\Debug\net10.0-windows\Ryven.exe`. The [Discord bot](DiscordBot/README.md) runs separately and is optional.

</details>

## Security and credits

Use [private vulnerability reporting](https://github.com/soax-labs/Ryven/security/advisories/new) for security issues. Remove account details, tokens, private links and local paths from public screenshots and logs. See the [security policy](.github/SECURITY.md).

Ryven is an independent project by **Soax Labs**, based on [Corestrap](https://github.com/selvoxel/corestrap) (formerly Bloxstrap) by pizzaboxer and contributors. Built with [egui](https://github.com/emilk/egui) and [WPF UI](https://github.com/lepoco/wpfui). [MIT license](LICENSE).

Ryven is not affiliated with Roblox Corporation or the Corestrap project.
