// Oneko : https://github.com/rahulde2007/Oneko

(function (global) {
  "use strict";

  const CDN_BASE_URL = "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/";

  const BUNDLED_SKINS = {
    default: "assets/oneko.gif",
    classic: "assets/sprites/oneko-classic.gif",
    dog: "assets/sprites/oneko-dog.gif",
    tora: "assets/sprites/oneko-tora.gif",
    maia: "assets/sprites/oneko-maia.gif",
    vaporwave: "assets/sprites/oneko-vaporwave.gif",
    "tabby-goldtail": "assets/sprites/oneko-tabby-goldtail.gif",
  };

  const SPRITE_SETS = {
    idle: [[-3, -3]],
    alert: [[-7, -3]],
    scratchSelf: [
      [-5, 0],
      [-6, 0],
      [-7, 0],
    ],
    scratchWallN: [
      [0, 0],
      [0, -1],
    ],
    scratchWallS: [
      [-7, -1],
      [-6, -2],
    ],
    scratchWallE: [
      [-2, -2],
      [-2, -3],
    ],
    scratchWallW: [
      [-4, 0],
      [-4, -1],
    ],
    tired: [[-3, -2]],
    sleeping: [
      [-2, 0],
      [-2, -1],
    ],
    N: [
      [-1, -2],
      [-1, -3],
    ],
    NE: [
      [0, -2],
      [0, -3],
    ],
    E: [
      [-3, 0],
      [-3, -1],
    ],
    SE: [
      [-5, -1],
      [-5, -2],
    ],
    S: [
      [-6, -3],
      [-7, -2],
    ],
    SW: [
      [-5, -3],
      [-6, -1],
    ],
    W: [
      [-4, -2],
      [-4, -3],
    ],
    NW: [
      [-1, 0],
      [-1, -1],
    ],
  };

  function detectBaseUrl(scriptEl) {
    try {
      if (scriptEl && scriptEl.src) {
        return new URL("./", scriptEl.src).href;
      }
    } catch (_) {
      // Fall back to CDN base URL.
    }
    return CDN_BASE_URL;
  }

  function isReducedMotionEnabled() {
    if (typeof global.matchMedia !== "function") return false;
    try {
      const mq = global.matchMedia("(prefers-reduced-motion: reduce)");
      return mq === true || (mq && mq.matches === true);
    } catch (_) {
      return false;
    }
  }

  function safeStorageGet(key) {
    try {
      return global.localStorage ? global.localStorage.getItem(key) : null;
    } catch (_) {
      return null;
    }
  }

  function safeStorageSet(key, value) {
    try {
      if (global.localStorage) {
        global.localStorage.setItem(key, value);
      }
    } catch (_) {
      // Ignore storage errors in restricted contexts.
    }
  }

  function parseBoolean(val, fallback) {
    if (val === undefined || val === null) return fallback;
    if (val === "") return true;
    if (typeof val === "boolean") return val;
    const norm = String(val).trim().toLowerCase();
    if (norm === "true" || norm === "1" || norm === "yes") return true;
    if (norm === "false" || norm === "0" || norm === "no") return false;
    return fallback;
  }

  function parseNumber(val, fallback) {
    if (val === undefined || val === null || val === "") return fallback;
    const num = Number(val);
    return Number.isFinite(num) ? num : fallback;
  }

  const currentScript = typeof document !== "undefined" ? document.currentScript : null;
  const SCRIPT_BASE_URL = detectBaseUrl(currentScript);

  function resolveSkinUrl(skinOrUrl, baseUrl) {
    const base = baseUrl || SCRIPT_BASE_URL;
    if (!skinOrUrl || typeof skinOrUrl !== "string") {
      return base + BUNDLED_SKINS.default;
    }
    const trimmed = skinOrUrl.trim();
    const lower = trimmed.toLowerCase();
    if (Object.prototype.hasOwnProperty.call(BUNDLED_SKINS, lower)) {
      return base + BUNDLED_SKINS[lower];
    }
    return trimmed;
  }

  class Oneko {
    constructor(options) {
      const opts = options || {};
      this._baseUrl = opts.baseUrl || SCRIPT_BASE_URL;
      this._reducedMotion = isReducedMotionEnabled();
      this._destroyed = false;
      this._paused = false;
      this._followCursor = opts.followCursor !== undefined ? Boolean(opts.followCursor) : true;
      this._persistPosition = Boolean(opts.persistPosition);
      this._storageKey = opts.storageKey || "oneko";

      this._speed = Math.max(1, parseNumber(opts.speed, 10));
      this._size = Math.max(16, parseNumber(opts.size, 32));
      this._posX = parseNumber(opts.x, 32);
      this._posY = parseNumber(opts.y, 32);
      this._mouseX = this._posX;
      this._mouseY = this._posY;

      this._frameCount = 0;
      this._idleTime = 0;
      this._idleAnimation = null;
      this._idleAnimationFrame = 0;
      this._interval = null;
      this._listeners = typeof AbortController !== "undefined" ? new AbortController() : null;
      this._el = null;
      this._skin = opts.skin || "default";

      if (this._reducedMotion || typeof document === "undefined") {
        return;
      }

      this._init();
    }

    _init() {
      if (this._persistPosition) {
        try {
          const raw = safeStorageGet(this._storageKey);
          const stored = raw ? JSON.parse(raw) : null;
          if (stored && Number.isFinite(stored.nekoPosX) && Number.isFinite(stored.nekoPosY)) {
            this._posX = stored.nekoPosX;
            this._posY = stored.nekoPosY;
            this._mouseX = Number.isFinite(stored.mousePosX) ? stored.mousePosX : this._posX;
            this._mouseY = Number.isFinite(stored.mousePosY) ? stored.mousePosY : this._posY;
            this._frameCount = Number.isFinite(stored.frameCount) ? stored.frameCount : 0;
            this._idleTime = Number.isFinite(stored.idleTime) ? stored.idleTime : 0;
            this._idleAnimation = stored.idleAnimation || null;
            this._idleAnimationFrame = Number.isFinite(stored.idleAnimationFrame) ? stored.idleAnimationFrame : 0;
          }
        } catch (_) {
          // Ignore malformed persisted state.
        }
      }

      const el = document.createElement("div");
      el.className = "oneko-cat";
      if (!document.getElementById("oneko")) {
        el.id = "oneko";
      }
      el.setAttribute("aria-hidden", "true");
      el.style.position = "fixed";
      el.style.pointerEvents = "none";
      el.style.imageRendering = "pixelated";
      el.style.zIndex = "2147483647";
      el.style.backgroundRepeat = "no-repeat";

      this._el = el;
      this._applySizeStyles();
      this.setSkin(this._skin);
      this._setSprite("idle", 0);
      this._clampToViewport();
      this._renderPosition();

      const attach = () => {
        if (this._destroyed || !document.body) return;
        if (!el.isConnected) {
          document.body.appendChild(el);
        }
        this._bindEvents();
        this._startLoop();
      };

      if (document.body) {
        attach();
      } else {
        document.addEventListener("DOMContentLoaded", attach, { once: true });
      }
    }

    _bindEvents() {
      const signal = this._listeners ? this._listeners.signal : undefined;
      const onPointerMove = (clientX, clientY) => {
        if (!this._followCursor) return;
        this._mouseX = clientX;
        this._mouseY = clientY;
      };

      document.addEventListener(
        "mousemove",
        (event) => onPointerMove(event.clientX, event.clientY),
        signal ? { signal } : false
      );

      document.addEventListener(
        "touchstart",
        (event) => {
          if (event.touches && event.touches.length > 0) {
            onPointerMove(event.touches[0].clientX, event.touches[0].clientY);
          }
        },
        signal ? { passive: true, signal } : { passive: true }
      );

      document.addEventListener(
        "touchmove",
        (event) => {
          if (event.touches && event.touches.length > 0) {
            onPointerMove(event.touches[0].clientX, event.touches[0].clientY);
          }
        },
        signal ? { passive: true, signal } : { passive: true }
      );

      global.addEventListener(
        "resize",
        () => {
          this._clampToViewport();
          this._renderPosition();
        },
        signal ? { signal } : false
      );

      if (this._persistPosition) {
        global.addEventListener(
          "beforeunload",
          () => {
            if (!this._el) return;
            safeStorageSet(
              this._storageKey,
              JSON.stringify({
                nekoPosX: this._posX,
                nekoPosY: this._posY,
                mousePosX: this._mouseX,
                mousePosY: this._mouseY,
                frameCount: this._frameCount,
                idleTime: this._idleTime,
                idleAnimation: this._idleAnimation,
                idleAnimationFrame: this._idleAnimationFrame,
              })
            );
          },
          signal ? { signal } : false
        );
      }
    }

    _startLoop() {
      if (this._interval !== null) return;
      this._interval = global.setInterval(() => {
        if (this._destroyed || !this._el) {
          this.destroy();
          return;
        }
        if (!this._el.isConnected) {
          this.destroy();
          return;
        }
        if (!this._paused) {
          this._frame();
        }
      }, 100);
    }

    _applySizeStyles() {
      if (!this._el) return;
      this._el.style.width = `${this._size}px`;
      this._el.style.height = `${this._size}px`;
      this._el.style.backgroundSize = `${this._size * 8}px ${this._size * 4}px`;
    }

    _setSprite(name, frame) {
      if (!this._el) return;
      const set = SPRITE_SETS[name] || SPRITE_SETS.idle;
      const sprite = set[frame % set.length];
      this._el.style.backgroundPosition = `${sprite[0] * this._size}px ${sprite[1] * this._size}px`;
    }

    _resetIdleAnimation() {
      this._idleAnimation = null;
      this._idleAnimationFrame = 0;
    }

    _idle() {
      this._idleTime += 1;

      if (
        this._idleTime > 10 &&
        Math.floor(Math.random() * 200) === 0 &&
        this._idleAnimation === null
      ) {
        const half = this._size / 2;
        const vw = global.innerWidth || 1024;
        const vh = global.innerHeight || 768;
        const available = ["sleeping", "scratchSelf"];

        if (this._posX < half + 16) available.push("scratchWallW");
        if (this._posY < half + 16) available.push("scratchWallN");
        if (this._posX > vw - half - 16) available.push("scratchWallE");
        if (this._posY > vh - half - 16) available.push("scratchWallS");

        this._idleAnimation = available[Math.floor(Math.random() * available.length)];
      }

      switch (this._idleAnimation) {
        case "sleeping":
          if (this._idleAnimationFrame < 8) {
            this._setSprite("tired", 0);
            break;
          }
          this._setSprite("sleeping", Math.floor(this._idleAnimationFrame / 4));
          if (this._idleAnimationFrame > 192) {
            this._resetIdleAnimation();
          }
          break;
        case "scratchWallN":
        case "scratchWallS":
        case "scratchWallE":
        case "scratchWallW":
        case "scratchSelf":
          this._setSprite(this._idleAnimation, this._idleAnimationFrame);
          if (this._idleAnimationFrame > 9) {
            this._resetIdleAnimation();
          }
          break;
        default:
          this._setSprite("idle", 0);
          return;
      }

      this._idleAnimationFrame += 1;
    }

    _frame() {
      this._frameCount += 1;
      const diffX = this._posX - this._mouseX;
      const diffY = this._posY - this._mouseY;
      const distance = Math.sqrt(diffX * diffX + diffY * diffY);
      const stopDistance = Math.max(this._speed, 48 * (this._size / 32));

      if (!this._followCursor || distance < stopDistance) {
        this._idle();
        return;
      }

      this._idleAnimation = null;
      this._idleAnimationFrame = 0;

      if (this._idleTime > 1) {
        this._setSprite("alert", 0);
        this._idleTime = Math.min(this._idleTime, 7) - 1;
        return;
      }

      let direction = "";
      direction += diffY / distance > 0.5 ? "N" : "";
      direction += diffY / distance < -0.5 ? "S" : "";
      direction += diffX / distance > 0.5 ? "W" : "";
      direction += diffX / distance < -0.5 ? "E" : "";
      this._setSprite(direction || "idle", this._frameCount);

      this._posX -= (diffX / distance) * this._speed;
      this._posY -= (diffY / distance) * this._speed;

      this._clampToViewport();
      this._renderPosition();
    }

    _clampToViewport() {
      const half = this._size / 2;
      const vw = global.innerWidth || 1024;
      const vh = global.innerHeight || 768;
      const maxX = Math.max(half, vw - half);
      const maxY = Math.max(half, vh - half);

      this._posX = Math.min(Math.max(half, this._posX), maxX);
      this._posY = Math.min(Math.max(half, this._posY), maxY);
    }

    _renderPosition() {
      if (!this._el) return;
      const half = this._size / 2;
      this._el.style.left = `${this._posX - half}px`;
      this._el.style.top = `${this._posY - half}px`;
    }

    pause() {
      this._paused = true;
      return this;
    }

    resume() {
      this._paused = false;
      return this;
    }

    setSpeed(speed) {
      this._speed = Math.max(1, parseNumber(speed, this._speed));
      return this;
    }

    setSize(size) {
      this._size = Math.max(16, parseNumber(size, this._size));
      this._applySizeStyles();
      this._clampToViewport();
      this._renderPosition();
      return this;
    }

    setFollowCursor(enabled) {
      this._followCursor = Boolean(enabled);
      return this;
    }

    moveTo(x, y) {
      this._posX = parseNumber(x, this._posX);
      this._posY = parseNumber(y, this._posY);
      this._clampToViewport();
      this._renderPosition();
      return this;
    }

    setSkin(skinOrUrl) {
      this._skin = skinOrUrl || "default";
      if (!this._el) return this;

      const resolvedUrl = resolveSkinUrl(this._skin, this._baseUrl);
      const fallbackUrl = resolveSkinUrl("default", this._baseUrl);
      this._el.style.backgroundImage = `url("${resolvedUrl}")`;

      if (typeof global.Image === "function" && resolvedUrl !== fallbackUrl) {
        const probe = new global.Image();
        probe.onerror = () => {
          if (!this._destroyed && this._el) {
            this._el.style.backgroundImage = `url("${fallbackUrl}")`;
          }
        };
        probe.src = resolvedUrl;
      }

      return this;
    }

    destroy() {
      if (this._destroyed) return;
      this._destroyed = true;

      if (this._interval !== null) {
        global.clearInterval(this._interval);
        this._interval = null;
      }

      if (this._listeners) {
        this._listeners.abort();
      }

      if (this._el && this._el.parentNode) {
        this._el.parentNode.removeChild(this._el);
      }
      this._el = null;

      if (global.__onekoAutoInstance === this) {
        global.__onekoAutoInstance = null;
      }
    }
  }

  Oneko.skins = Object.keys(BUNDLED_SKINS);
  Oneko.resolveSkinUrl = resolveSkinUrl;

  if (!global.Oneko) {
    global.Oneko = Oneko;
  }

  // Auto-initialize once unless explicitly disabled via data-manual="true" or window.ONEKO_MANUAL_INIT.
  if (typeof document !== "undefined" && !global.ONEKO_MANUAL_INIT) {
    const dataset = currentScript && currentScript.dataset ? currentScript.dataset : {};
    const manual = parseBoolean(dataset.manual, false);

    if (!manual && !global.__onekoAutoInstance) {
      global.__onekoAutoInstance = new Oneko({
        baseUrl: SCRIPT_BASE_URL,
        skin: dataset.cat || dataset.skin || "default",
        speed: parseNumber(dataset.speed, 10),
        size: parseNumber(dataset.size, 32),
        x: parseNumber(dataset.x, 32),
        y: parseNumber(dataset.y, 32),
        followCursor: parseBoolean(dataset.followCursor, true),
        persistPosition: parseBoolean(dataset.persistPosition, true),
      });
    }
  }

  if (typeof module !== "undefined" && module.exports) {
    module.exports = Oneko;
  }
})(typeof window !== "undefined" ? window : globalThis);
