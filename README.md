<!-- markdownlint-disable MD013 MD033 MD041 -->
<div align="center">

<img src="assets/icon.png" alt="Oneko logo" width="128" height="128" />

# Oneko

**A tiny pixel-art cat that chases your cursor across Windows — and on any website.**

*A tiny desktop companion that follows your cursor.*

[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011%20(x64)-0078D6?logo=windows&logoColor=white)](#windows-desktop-edition)
[![.NET 8](https://img.shields.io/badge/.NET_8-WPF-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![JavaScript](https://img.shields.io/badge/JavaScript-Vanilla-F7DF1E?logo=javascript&logoColor=222)](https://developer.mozilla.org/en-US/docs/Web/JavaScript)
[![Web](https://img.shields.io/badge/Web-CDN%20%26%20Demo-28D160)](#web-edition)
[![MIT License](https://img.shields.io/badge/License-MIT-blue)](LICENSE)
[![GitHub Stars](https://img.shields.io/github/stars/rahulde2007/Oneko?style=social)](https://github.com/rahulde2007/Oneko)

[Windows Desktop](#windows-desktop-edition) • [Web Embedding](#web-edition) • [Available Skins](#available-skins)

</div>
<!-- markdownlint-enable MD013 MD033 MD041 -->

---

## Introduction

**Oneko** is a lightweight pixel-art desktop cat companion that follows your cursor across Windows, paired with an embeddable vanilla JavaScript edition for websites. It brings the classic 1989 cursor-chasing cat behavior to Windows 10/11 and any webpage with 6 bundled sprite skins.

## Preview

![Oneko - Cat Follows Cursor](assets/oneko.png)

## Install

### Windows (Prebuilt Executable)

1. **Step 1 — Download Oneko**

   Open the [GitHub `v1.0.0` Pre-release](https://github.com/rahulde2007/Oneko/releases/tag/v1.0.0) and download **`Oneko.exe`** from the **Assets** section.

2. **Step 2 — Run Oneko**

   Double-click the downloaded `Oneko.exe`. It is a self-contained Windows x64 executable (no separate .NET runtime required) that starts as a desktop companion and appears in your Windows system tray.

3. **Step 3 — Configure Oneko**

   Right-click the Oneko tray icon to access **About Oneko**, **Open Settings**, **Pause / Resume Cat**, **Hide / Show Cat**, **Start with Windows**, **Check for Updates**, and **Exit**. From **Open Settings**, you can customize cat size, movement speed, opacity, and skins.

4. **Step 4 — Start with Windows (Optional)**

   Right-click the Oneko tray icon and click **Start with Windows** to launch Oneko automatically when you sign in.

### Optional: Run from Source

Requires **Windows 10 or Windows 11 (x64)** and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`winget install Microsoft.DotNet.SDK.8`):

```powershell
git clone https://github.com/rahulde2007/Oneko.git
cd Oneko
dotnet restore
dotnet build src/Oneko.Windows/Oneko.Windows.csproj -c Release
.\scripts\run.ps1 -ShowSettings
```

### Web Edition

To embed Oneko on a website using zero-dependency JavaScript, see the [Web Edition guide](src/Oneko.Web/README.md).

## Features

- **Windows Desktop Companion (`src/Oneko.Windows/`)** — Transparent, click-through, always-on-top WPF overlay with Win32 global cursor tracking and `PerMonitorV2` multi-monitor DPI support.
- **System Tray & Settings** — Minimal dark tray menu (`About Oneko`, `Open Settings`, `Pause / Resume Cat`, `Hide / Show Cat`, `Start with Windows`, `Check for Updates`, `Exit`) and a single-page Settings window for size, speed, opacity, display selection, startup, and updates.
- **Skins & Local Marketplace** — 6 bundled 256×128 GIF skins (`classic`, `dog`, `tora`, `maia`, `vaporwave`, `tabby-goldtail`), custom GIF validation, and an offline-safe Skin Marketplace (`marketplace/manifest.json`).
- **Web Edition (`src/Oneko.Web/`)** — Zero-dependency `oneko.js` widget with HTML `data-*` attributes, JavaScript `Oneko` API, touch support, `prefers-reduced-motion`, and an interactive playground in `demo-website/`.

## How it works

On Windows, Oneko samples the global cursor position and runs a 100 ms simulation loop that moves the cat in 8 directions across your desktop without blocking clicks or stealing focus. When the cursor stops, the cat transitions into idle, alert, tired, sleeping, or scratching animations. Your size (`1.1×` default), speed (`1.0×` default), opacity (`100%` default), skin, and startup preferences are saved atomically in `%LOCALAPPDATA%\Oneko\settings.json`.

## Architecture

```text
Oneko/
├── assets/                 # Shared icon.png and preview image
├── demo-website/           # Interactive web playground and embed code generator
├── marketplace/            # Remote skin catalog (manifest.json)
├── scripts/                # PowerShell setup, run, build, install, uninstall scripts
├── src/
│   ├── Oneko.Windows/      # Native C# / .NET 8 WPF desktop application
│   └── Oneko.Web/          # Embeddable JavaScript edition and sprite assets
├── tests/                  # Windows (xUnit) and Web (Node.js) test suites
├── CONTRIBUTING.md
├── SECURITY.md
└── LICENSE
```

- **Windows (`src/Oneko.Windows/`):** Separates simulation (`Engine/`), Win32 input/rendering, atomic JSON settings, skin management, tray integration, and WPF views.
- **Web (`src/Oneko.Web/`):** Self-contained `oneko.js` engine (plus `oneko-webring.js` and `oneko-ie6.js`) with automatic CDN and relative sprite resolution.

## Credits & License

- **Author:** Rahul De
- **Original Concept:** Masayuki Koba (1989 *oneko*)
- **Third-Party Sprites:** `dog`, `tora`, `maia`, and `vaporwave` are credited to `kyrie25` (`kyrie25/spicetify-oneko`) in [marketplace/manifest.json](marketplace/manifest.json). *(No separate third-party sprite license file is bundled in this repository.)*
- **License:** Project source code is licensed under the [MIT License](LICENSE) (`Copyright © 2026 Rahul De`).

<div align="center">

If you enjoy **Oneko**, consider giving it a star on GitHub!

[![Star on GitHub](https://img.shields.io/badge/Star_on_GitHub-rahulde2007%2FOneko-181717?logo=github)](https://github.com/rahulde2007/Oneko)

[Report a Bug](.github/ISSUE_TEMPLATE/bug_report.yml) • [Request a Feature](.github/ISSUE_TEMPLATE/feature_request.yml) • [Contribute](CONTRIBUTING.md)

</div>
<!-- markdownlint-enable MD033 -->