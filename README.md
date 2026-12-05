<div align="center">

# ONEKO

### A Cat That Chases Your Cursor

A tiny, dependency-free vanilla JavaScript script that adds a pixel-art cat to any website to follow your mouse cursor and idle when it catches up.

![HTML5](https://img.shields.io/badge/HTML5-E34F26?style=for-the-badge&logo=html5&logoColor=white)
![Vanilla JavaScript](https://img.shields.io/badge/Vanilla_JavaScript-F7DF1E?style=for-the-badge&logo=javascript&logoColor=black)
![License: MIT](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)

</div>

---

## Project Preview

<div align="center">

### Meet Oneko

![Oneko - Cat Follows Cursor](assets/oneko.png)

</div>

---

## About the Project

**ONEKO** is a lightweight (~7 KB), zero-dependency vanilla JavaScript widget that places an animated 32×32 pixel-art cat on any web page. The cat tracks your mouse cursor across the viewport, plays a brief "alert" reaction before giving chase, and runs toward the pointer at a steady pace.

Once it reaches the cursor, the cat settles into idle behavior—falling asleep, scratching itself, or scratching the nearest edge of the screen.

> **Note:** This project is based on the original [oneko.js](https://github.com/adryd325/oneko.js) by **adryd**, which is inspired by the classic Neko desktop program. The original MIT copyright notice is kept in `LICENSE`.

---

## Key Features

- **8-Direction Cursor Tracking** — Moves toward the mouse pointer at a fixed speed (`10px` per frame) using directional sprites (`N`, `NE`, `E`, `SE`, `S`, `SW`, `W`, `NW`).
- **Alert Reaction** — Displays an alert sprite briefly before chasing the cursor after being idle.
- **Random Idle Animations** — When near the cursor, randomly transitions into sleeping, scratching itself, or scratching screen walls (`N`, `S`, `E`, `W`) when close to viewport edges.
- **Non-Intrusive & Accessible** — Sets `pointer-events: none` so it never blocks clicks, and `aria-hidden="true"` so screen readers ignore it.
- **Reduced Motion Support** — Checks `prefers-reduced-motion: reduce` and exits immediately if enabled.
- **Position Persistence** — Saves and restores the cat's position and animation state in `localStorage` across page reloads (configurable).
- **Custom Sprite Support** — Override the default `oneko.gif` sprite sheet using the `data-cat` attribute on the `<script>` tag.
- **Automatic Cleanup** — Detects if the `#oneko` element is removed from the DOM (`isConnected`) and automatically clears its interval and aborts event listeners.
- **Script Variants** — Includes `oneko-webring.js` (passes the cat's position between linked sites via URL parameters) and `oneko-ie6.js` (legacy Internet Explorer support).
- **Zero Dependencies** — Pure vanilla JavaScript weighing roughly 7 KB.

---

## Technologies Used

| Technology | Role |
| --- | --- |
| **Vanilla JavaScript** | Core cursor tracking, 100 ms animation loop, sprite switching, `localStorage` persistence, and DOM cleanup |
| **HTML5** | Demo page (`demo.html`) and `<script>` tag integration via `data-*` attributes |
| **GIF Sprite Sheet** | Pixel-art animation frames (`oneko.gif`) rendered via CSS `background-position` |

---

## Project Structure

```text
Oneko/
├── assets/
│   └── oneko.png        # Project preview image
├── demo.html            # Minimal HTML page demonstrating oneko.js
├── LICENSE              # MIT License (including original copyright notice)
├── oneko-ie6.js         # Legacy Internet Explorer variant
├── oneko-webring.js     # Webring variant passing position via URL params
├── oneko.gif            # 32x32 pixel-art cat sprite sheet
├── oneko.js             # Main dependency-free script (~7 KB)
└── README.md            # Project documentation
```

---

## Getting Started

### Prerequisites

- A modern web browser
- [VS Code](https://code.visualstudio.com/) with the **Live Server** extension, or Python 3 for a local HTTP server

### Run Locally

1. **Clone the repository**
   ```bash
   git clone https://github.com/your-username/Oneko.git
   ```
2. **Open in VS Code**
   ```bash
   cd Oneko
   code .
   ```
3. **Start a local server**
   - Using **VS Code Live Server**: Right-click `demo.html` and select **Open with Live Server**.
   - Or using **Python**:
     ```bash
     python -m http.server 8000
     ```
     Then open `http://localhost:8000/demo.html` in your browser.

### Usage

Add the script tag just before the closing `</body>` tag of your HTML page:

```html
<script src="./oneko.js" data-cat="./oneko.gif"></script>
```

To disable saving the cat's position in `localStorage`, add `data-persist-position="false"`:

```html
<script src="./oneko.js" data-cat="./oneko.gif" data-persist-position="false"></script>
```

---

## How It Works

- **Cursor Tracking** — A `mousemove` listener updates `mousePosX` and `mousePosY` from `event.clientX` and `event.clientY`.
- **100 ms Frame Loop** — A `setInterval` callback runs every `100 ms`, checking `nekoEl.isConnected` to clean up automatically if the element is removed before executing `frame()`.
- **Distance Threshold** — Computes Euclidean distance between the cat and the cursor; if `distance < 10` (`nekoSpeed`) or `distance < 48`, the cat stops chasing and runs `idle()`.
- **Sprite Switching** — `setSprite()` maps the current state or 8-way direction to grid coordinates in `spriteSets` and updates `backgroundPosition` in `32px` increments.
- **Idle Animations** — After idling briefly, `idle()` randomly triggers `sleeping` (preceded by `tired`), `scratchSelf`, or wall-scratching animations (`scratchWallN`, `scratchWallS`, `scratchWallE`, `scratchWallW`) when within `32px` of a viewport edge.
- **Position Persistence** — When enabled, `beforeunload` serializes the cat's coordinates, frame counters, idle state, and `backgroundPosition` to `localStorage` under the `"oneko"` key and restores them on initialization.

---

## Future Improvements

- **Touch & Mobile Support** — Track `touchstart` / `touchmove` events so the cat follows finger gestures on mobile devices.
- **Safer `localStorage` Handling** — Wrap `localStorage.getItem` and `localStorage.setItem` calls in `try/catch` blocks to handle restricted storage or private browsing modes gracefully.
- **`requestAnimationFrame` Smoothing** — Decouple movement interpolation from the `100 ms` sprite frame tick for smoother motion on high-refresh-rate displays.
- **Viewport Resize Handling** — Clamp the cat's position inside `window.innerWidth` and `window.innerHeight` on `resize` events so it never stays off-screen when a window shrinks.

---

## Acknowledgements

- Original **oneko.js** created by **[adryd](https://github.com/adryd325/oneko.js)**.
- Inspired by the classic **Neko** desktop program.
- The original MIT copyright notice is preserved in `LICENSE`.

---

<div align="center">

### Author

**RAHUL DE**

### License

[![License: MIT](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

Created with ❤️ by **RAHUL DE**

</div>
