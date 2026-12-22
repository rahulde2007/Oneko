# Oneko.Web

Embeddable, zero-dependency vanilla JavaScript edition of **Oneko** for websites.

- **Interactive Demo Source:** [`demo-website/`](../../demo-website/index.html)
- **Repository:** [`https://github.com/rahulde2007/Oneko`](https://github.com/rahulde2007/Oneko)
- **Looking for the Windows 10/11 app?** See the [root README](../../README.md#windows-desktop-edition).

---

## What It Does

`oneko.js` renders a lightweight `position: fixed` pixel-art cat (`div.oneko-cat`) that follows mouse movement and touch input across the browser viewport using an 8×4 GIF sprite sheet on a 100 ms animation loop, while keeping `pointer-events: none` and `aria-hidden="true"` so page interactions are never blocked.

---

## Browser Compatibility

- **Modern Browsers (`oneko.js`, `oneko-webring.js`):** Chrome, Edge, Firefox, and Safari (uses ES6 classes, `URL`, `matchMedia`, and `AbortController` when available).
- **Mobile & Touch:** Listens to `touchstart` and `touchmove` (`{ passive: true }`) and clamps the cat inside `window.innerWidth × window.innerHeight` on `resize`.
- **Legacy IE (`oneko-ie6.js`):** Separate compatibility script for legacy Internet Explorer browsers.

---

## Installation & Initialization

### Option 1: CDN (Recommended)

Add this snippet before `</body>` on any webpage:

<!-- markdownlint-disable MD013 -->
```html
<script src="https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js"></script>
```
<!-- markdownlint-enable MD013 -->

`oneko.js` detects its own script directory via `document.currentScript.src` (falling back to the jsDelivr CDN base URL) so `assets/oneko.gif` and `assets/sprites/` resolve cleanly on any third-party domain.

### Option 2: Self-Hosted

Copy `src/Oneko.Web/oneko.js` and `src/Oneko.Web/assets/` to your web server and include:

```html
<script src="./oneko.js"></script>
```

### Auto-Initialization vs Manual Mode

- By default, loading `oneko.js` spawns one instance (`window.__onekoAutoInstance`) and ignores duplicate auto-initialization if loaded twice.
- Set `data-manual="true"` on the `<script>` tag (or `window.ONEKO_MANUAL_INIT = true`) to disable auto-spawning and create/control instances via `new Oneko(...)`.

---

## HTML `data-*` Configuration

<!-- markdownlint-disable MD013 -->
```html
<script
  src="https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js"
  data-skin="tora"
  data-speed="12"
  data-size="40"
  data-x="120"
  data-y="120"
  data-follow-cursor="true"
  data-persist-position="false"
></script>
```

| Attribute | Default | Description |
| --- | --- | --- |
| `data-skin` / `data-cat` | `"default"` | Bundled skin name or custom GIF URL |
| `data-speed` | `10` | Speed in pixels per 100 ms tick (minimum `1`) |
| `data-size` | `32` | Rendered size in pixels (minimum `16`) |
| `data-x` / `data-y` | `32` | Initial viewport coordinates |
| `data-follow-cursor` | `"true"` | Follow cursor and touch movement |
| `data-persist-position` | `"true"` | Persist coordinates in `localStorage` across reloads |
| `data-manual` | `"false"` | Set `"true"` to skip auto-spawning |
<!-- markdownlint-enable MD013 -->

---

## JavaScript API

<!-- markdownlint-disable MD013 -->
```html
<script src="https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js" data-manual="true"></script>
<script>
  const cat = new Oneko({
    skin: "tora",
    speed: 12,
    size: 36,
    x: 100,
    y: 100,
    followCursor: true,
    persistPosition: false,
    storageKey: "oneko"
  });

  cat.setSkin("vaporwave");
  cat.setSpeed(14);
  cat.setSize(48);
  cat.setFollowCursor(true);
  cat.moveTo(250, 250);
  cat.pause();
  cat.resume();
  cat.destroy();
</script>
```
<!-- markdownlint-enable MD013 -->

### Constructor Options (`new Oneko(options)`)

- `skin` (default `"default"`): Bundled skin ID or custom GIF URL
- `speed` (default `10`, min `1`): Pixels moved per 100 ms tick
- `size` (default `32`, min `16`): Rendered square size in pixels
- `x`, `y` (default `32`): Initial coordinates
- `followCursor` (default `true`): Enable/disable chasing
- `persistPosition` (default `false` in JS API): Persist position in `localStorage`
- `storageKey` (default `"oneko"`): `localStorage` key
- `baseUrl`: Override base URL used for bundled skin resolution

### Methods & Static Helpers

- `cat.pause()`, `cat.resume()` — Pause or resume the 100 ms tick loop
- `cat.setSkin(skinOrUrl)` — Switch bundled skin or load a custom GIF (falls back to `"default"` if image fails to load)
- `cat.setSpeed(speed)` — Update movement speed (clamped to `>= 1`)
- `cat.setSize(size)` — Update rendered size (clamped to `>= 16`) and re-clamp to viewport
- `cat.setFollowCursor(enabled)` — Toggle cursor/touch chasing
- `cat.moveTo(x, y)` — Move cat immediately (clamped inside viewport)
- `cat.destroy()` — Stop interval, abort listeners, and remove DOM element
- `Oneko.skins` — List of bundled skin keys
- `Oneko.resolveSkinUrl(skinOrUrl, baseUrl)` — Resolve a skin key or URL

---

## Available Skins

6 bundled 256×128 (8×4 grid, 32×32 cells) skins are included:

- `default` (`assets/oneko.gif`) / `classic` (`assets/sprites/oneko-classic.gif`)
- `dog` (`assets/sprites/oneko-dog.gif`)
- `tora` (`assets/sprites/oneko-tora.gif`)
- `maia` (`assets/sprites/oneko-maia.gif`)
- `vaporwave` (`assets/sprites/oneko-vaporwave.gif`)
- `tabby-goldtail` (`assets/sprites/oneko-tabby-goldtail.gif`)

You can also pass any custom 8×4 GIF URL to `data-skin` or `cat.setSkin(...)`.

---

## Limitations

- **Reduced Motion:** When `prefers-reduced-motion: reduce` is active, `new Oneko(...)` intentionally does not spawn or animate the cat.
- **Viewport Scope:** The Web Edition runs inside the browser viewport (`0..innerWidth`, `0..innerHeight`) and cannot move outside the browser window.
- **Legacy Browsers:** `oneko.js` targets modern browsers; use `oneko-ie6.js` for legacy Internet Explorer.

---

## Local Development & Testing

```powershell
# Syntax checks
node --check src\Oneko.Web\oneko.js
node --check src\Oneko.Web\oneko-webring.js
node --check src\Oneko.Web\oneko-ie6.js

# Unit tests
node --test tests\web\oneko.test.mjs

# Minimal local demo page
python -m http.server 8000 --directory src\Oneko.Web

# Full interactive demo website (from repository root)
python -m http.server 8000
# Open http://localhost:8000/demo-website/
```

---

## Files

- `oneko.js` — Main embeddable script with `Oneko` API, touch support, `prefers-reduced-motion`, and CDN asset resolution
- `oneko-webring.js` — Webring variant passing coordinates via URL parameters (`catx`, `caty`, `catdx`, `catdy`)
- `oneko-ie6.js` — Legacy Internet Explorer compatibility variant
- `demo.html` — Minimal local test page
- `assets/oneko.gif` — Classic 256×128 (8×4) sprite sheet
- `assets/sprites/` — Bundled alternate sprite sheets

---

## Author & License

- **Author:** Rahul De
- **Original Concept:** Masayuki Koba (1989 *oneko*)
- **Third-Party Sprite Artwork:** `dog`, `tora`, `maia`, and `vaporwave` credited to `kyrie25` (`kyrie25/spicetify-oneko`). *(No separate third-party sprite license file is bundled in this repository.)*
- **License:** Project code is licensed under the [MIT License](../../LICENSE).
