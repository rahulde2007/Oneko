## Summary

Describe what this pull request changes.

## Motivation

Explain why this change is needed or link the related issue.

## Change Type

- [ ] Bug fix
- [ ] Feature / enhancement
- [ ] Documentation
- [ ] Refactor / tests / CI

## Affected Areas

- [ ] Windows Desktop (`src/Oneko.Windows/`)
- [ ] Web Edition (`src/Oneko.Web/`)
- [ ] Demo Website (`demo-website/`)
- [ ] Documentation / Repository

## Verification Checklist

### Windows
- [ ] Built Release (`dotnet build src/Oneko.Windows/Oneko.Windows.csproj -c Release --nologo`)
- [ ] Ran Windows tests (`dotnet test tests/Oneko.Windows.Tests/Oneko.Windows.Tests.csproj -c Release --nologo`)

### Web & Demo Website
- [ ] Checked JS syntax (`node --check src/Oneko.Web/oneko.js` and `demo-website/app.js`)
- [ ] Ran Web tests (`node --test tests/web/oneko.test.mjs`)

### Documentation, Assets & Scope
- [ ] Updated `README.md` / `src/Oneko.Web/README.md` if public options or APIs changed
- [ ] Verified third-party sprite credits and licenses are preserved (no false ownership claims)
- [ ] Confirmed `reference/` and unrelated files were not modified

## Screenshots (if applicable)

Add before/after screenshots for UI or demo website changes.
