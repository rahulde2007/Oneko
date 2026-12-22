# Contributing to Oneko

Thank you for contributing to **Oneko**!

Oneko is maintained by **Rahul De** ([rahulde2007/Oneko](https://github.com/rahulde2007/Oneko)) and actively supports **two editions** plus an interactive demo website:

- **Windows Desktop Edition (`src/Oneko.Windows/`)** — Native C# / .NET 8 WPF desktop companion
- **Web Edition (`src/Oneko.Web/`)** — Zero-dependency embeddable JavaScript widget
- **Interactive Demo Website (`demo-website/`)** — Live playground and embed generator

---

## Repository Structure

<!-- markdownlint-disable MD013 -->
```text
Oneko/
├── .github/                     # Issue templates, PR template, GitHub Pages workflow
├── assets/                      # Shared icon.png and preview image
├── demo-website/                # Interactive demo website (GitHub Pages)
├── marketplace/                 # Remote skin catalog (manifest.json)
├── scripts/                     # Windows PowerShell setup, run, build, install scripts
├── src/
│   ├── Oneko.Web/               # Embeddable JS edition, variants, demo.html, sprites
│   └── Oneko.Windows/           # C# / .NET 8 WPF desktop application
├── tests/
│   ├── Oneko.Windows.Tests/     # xUnit test suite for Windows
│   └── web/                     # Node.js test suite for Web
└── reference/                   # Historical reference implementation (do not modify)
```
<!-- markdownlint-enable MD013 -->

---

## Prerequisites & Setup

### Clone the Repository

```powershell
git clone https://github.com/rahulde2007/Oneko.git
cd Oneko
```

### Windows Desktop Environment

- **OS:** Windows 10 or Windows 11 (x64)
- **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`winget install Microsoft.DotNet.SDK.8`)

```powershell
.\scripts\setup.ps1
.\scripts\run.ps1 -ShowSettings
```

### Web & Demo Website Environment

- **Runtime:** [Node.js](https://nodejs.org/) (v18+ recommended) for syntax checks and `node --test`
- **Local HTTP Server:** Python 3 (`python -m http.server`) or any static file server

---

## Build & Test Commands

### Windows Desktop

```powershell
# Run Windows unit tests (Debug or Release)
dotnet test tests\Oneko.Windows.Tests\Oneko.Windows.Tests.csproj -c Release --nologo

# Build self-contained win-x64 Release executable (dist\win-x64\Oneko.exe)
.\scripts\build.ps1
```

### Web Edition & Demo Website

```powershell
# JavaScript syntax checks
node --check src\Oneko.Web\oneko.js
node --check src\Oneko.Web\oneko-webring.js
node --check src\Oneko.Web\oneko-ie6.js
node --check demo-website\app.js

# Run Web unit tests
node --test tests\web\oneko.test.mjs

# Serve the interactive demo website locally
python -m http.server 8000
# Open http://localhost:8000/demo-website/
```

---

## Coding & Documentation Conventions

- **Windows (`src/Oneko.Windows/`):** Keep C# code modular with nullable reference types enabled, dispose native/HTTP/timer resources cleanly, and use `AtomicFile` for persistent JSON writes. Maintain 0 compiler warnings on Release builds.
- **Web (`src/Oneko.Web/`, `demo-website/`):** Keep zero framework/runtime dependencies, clean up event listeners and timers on `destroy()`, and respect `prefers-reduced-motion`.
- **Preservation:** Never modify `reference/` (kept intact as historical reference).
- **Documentation:** Update `README.md` or `src/Oneko.Web/README.md` if you change public APIs, CLI flags, settings defaults, or supported skins.

---

## Adding Skins & Third-Party Attribution

1. Sprite sheets must be valid `.gif` files arranged as an **8-column × 4-row** grid of **32×32 px** frames (`256×128 px` standard; Windows accepts up to `4096×4096 px`). The idle frame is at column 3, row 3.
2. Use lowercase filenames matching `oneko-<id>.gif` (letters, digits, `-`, `_`).
3. Test locally:
   - **Windows:** Import via **Settings → Appearance → Add Custom GIF...** or place in `%LOCALAPPDATA%\Oneko\Sprites\`.
   - **Web:** Pass the sprite URL to `data-skin` or `cat.setSkin(...)`.
4. **Attribution & Licensing:**
   - Project code is licensed under the [MIT License](LICENSE) (`Copyright © 2026 Rahul De`).
   - Never claim authorship of third-party sprites. Always credit the original sprite creator and verify that you have permission to redistribute any submitted artwork.

---

## Pull Requests & Commit Messages

- Use concise, descriptive commit messages (for example, `feat(windows): ...`, `fix(web): ...`, `docs: ...`).
- Keep PRs focused on a single concern and include test results from `dotnet test` and/or `node --test`.
- Use [Bug Report](.github/ISSUE_TEMPLATE/bug_report.yml) or [Feature Request](.github/ISSUE_TEMPLATE/feature_request.yml) templates for issues.
