# Security Policy

**Oneko** is maintained by **Rahul De** ([rahulde2007/Oneko](https://github.com/rahulde2007/Oneko)).

## Supported Components

| Component | Location | Supported |
| --- | --- | --- |
| Windows Desktop Edition (.NET 8 WPF) | `src/Oneko.Windows/` | Yes |
| Web Edition (`oneko.js`, `oneko-webring.js`) | `src/Oneko.Web/` | Yes |
| Interactive Demo Website | `demo-website/` | Yes |

Security fixes are applied on the `main` branch. Users are encouraged to run the latest source/Release build from `main` or the latest published GitHub Release.

## Reporting a Vulnerability

Please **do not open a public GitHub issue** for security vulnerabilities, as doing so exposes users before a fix is available.

Instead, report vulnerabilities privately through **GitHub Security Advisories**:

- [`https://github.com/rahulde2007/Oneko/security/advisories/new`](https://github.com/rahulde2007/Oneko/security/advisories/new)

### What to Include

- A clear description of the vulnerability and its potential impact.
- Step-by-step reproduction instructions or a minimal proof of concept.
- The affected component (`Oneko.Windows`, `Oneko.Web`, or `demo-website`) and commit/version.

## Responsible Disclosure

- Please allow time for the report to be investigated and patched before sharing details publicly.
- Do not include sensitive local paths, credentials, or unrelated user data in public issues or pull requests.

## Built-In Security Safeguards

- **Windows Marketplace & Updater (`src/Oneko.Windows/`):** Enforces HTTPS-only download URLs, strict byte limits (`5 MB` for skins, `200 MB` for release downloads), GIF dimension and header validation, path-traversal checks, and SHA-256 checksum reporting. Downloaded update packages are never executed automatically.
- **Web Edition (`src/Oneko.Web/`):** Uses `pointer-events: none`, avoids `eval` and unsafe HTML injection, and wraps `localStorage` access in `try/catch` blocks.
