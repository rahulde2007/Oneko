import test from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import vm from "node:vm";

const repoRoot = path.resolve(import.meta.dirname, "..", "..");
const onekoSource = fs.readFileSync(path.join(repoRoot, "src", "Oneko.Web", "oneko.js"), "utf8");

function createDomEnvironment({
  scriptSrc = "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js",
  dataset = {},
  reducedMotion = false,
  innerWidth = 1280,
  innerHeight = 720,
  failImageLoad = false,
} = {}) {
  const docListeners = new Map();
  const winListeners = new Map();
  const timers = new Map();
  let nextTimerId = 1;

  function addListener(map, type, fn, opts) {
    if (!map.has(type)) map.set(type, new Set());
    const entry = { fn };
    map.get(type).add(entry);
    if (opts && opts.signal) {
      opts.signal.addEventListener("abort", () => {
        map.get(type)?.delete(entry);
      });
    }
  }

  function dispatch(map, type, eventObj = {}) {
    const entries = map.get(type);
    if (!entries) return;
    for (const { fn } of [...entries]) {
      fn(eventObj);
    }
  }

  const bodyChildren = [];
  const body = {
    appendChild(el) {
      el.parentNode = body;
      el.isConnected = true;
      bodyChildren.push(el);
      return el;
    },
    removeChild(el) {
      const idx = bodyChildren.indexOf(el);
      if (idx >= 0) bodyChildren.splice(idx, 1);
      el.parentNode = null;
      el.isConnected = false;
      return el;
    },
  };

  const documentObj = {
    currentScript: { src: scriptSrc, dataset },
    body,
    getElementById(id) {
      return bodyChildren.find((c) => c.id === id) || null;
    },
    createElement(tag) {
      return {
        tagName: tag.toUpperCase(),
        id: "",
        className: "",
        isConnected: false,
        parentNode: null,
        attributes: {},
        style: {},
        setAttribute(k, v) {
          this.attributes[k] = String(v);
        },
      };
    },
    addEventListener(type, fn, opts) {
      addListener(docListeners, type, fn, opts);
    },
  };

  const storage = new Map();
  const windowObj = {
    innerWidth,
    innerHeight,
    localStorage: {
      getItem: (k) => (storage.has(k) ? storage.get(k) : null),
      setItem: (k, v) => storage.set(k, String(v)),
    },
    matchMedia: () => ({ matches: reducedMotion }),
    addEventListener(type, fn, opts) {
      addListener(winListeners, type, fn, opts);
    },
    setInterval(fn, ms) {
      const id = nextTimerId++;
      timers.set(id, { fn, ms });
      return id;
    },
    clearInterval(id) {
      timers.delete(id);
    },
    Image: class {
      set src(val) {
        this._src = val;
        if (failImageLoad && typeof this.onerror === "function") {
          this.onerror(new Error("404"));
        }
      }
    },
  };
  windowObj.window = windowObj;
  windowObj.document = documentObj;
  windowObj.AbortController = globalThis.AbortController;
  windowObj.URL = globalThis.URL;

  const context = vm.createContext(windowObj);
  vm.runInContext(onekoSource, context);

  return {
    window: windowObj,
    document: documentObj,
    bodyChildren,
    tickFrames(count = 1) {
      for (let i = 0; i < count; i++) {
        for (const { fn } of [...timers.values()]) {
          fn();
        }
      }
    },
    dispatchMouseMove(x, y) {
      dispatch(docListeners, "mousemove", { clientX: x, clientY: y });
    },
    dispatchTouchMove(x, y) {
      dispatch(docListeners, "touchmove", { touches: [{ clientX: x, clientY: y }] });
    },
    resizeViewport(w, h) {
      windowObj.innerWidth = w;
      windowObj.innerHeight = h;
      dispatch(winListeners, "resize", {});
    },
    reloadScript() {
      vm.runInContext(onekoSource, context);
    },
  };
}

test("CDN script resolves bundled and default skin URLs from script origin", () => {
  const env = createDomEnvironment({
    scriptSrc: "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js",
  });

  assert.equal(
    env.window.Oneko.resolveSkinUrl("default"),
    "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/assets/oneko.gif"
  );
  assert.equal(
    env.window.Oneko.resolveSkinUrl("tora"),
    "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/assets/sprites/oneko-tora.gif"
  );
  assert.equal(env.bodyChildren.length, 1);
  assert.equal(env.bodyChildren[0].style.pointerEvents, "none");
});

test("Prevents duplicate auto-initialization when script is loaded twice", () => {
  const env = createDomEnvironment();
  assert.equal(env.bodyChildren.length, 1);
  env.reloadScript();
  assert.equal(env.bodyChildren.length, 1);
});

test("JavaScript API supports pause, resume, speed, size, skin, multiple instances, and destroy", () => {
  const env = createDomEnvironment({ dataset: { manual: "true" } });
  assert.equal(env.bodyChildren.length, 0);

  const cat1 = new env.window.Oneko({ skin: "default", speed: 12, size: 48, x: 64, y: 64 });
  const cat2 = new env.window.Oneko({ skin: "vaporwave", speed: 15, size: 32, x: 200, y: 200 });
  assert.equal(env.bodyChildren.length, 2);

  env.dispatchMouseMove(400, 64);
  env.tickFrames(4);
  const movedX = parseFloat(env.bodyChildren[0].style.left);
  assert.ok(movedX > 40, `Expected cat1 to move right, left=${movedX}`);

  cat1.pause();
  const pausedLeft = env.bodyChildren[0].style.left;
  env.tickFrames(3);
  assert.equal(env.bodyChildren[0].style.left, pausedLeft);

  cat1.resume();
  cat1.setSpeed(20);
  cat1.setSize(64);
  assert.equal(env.bodyChildren[0].style.width, "64px");
  assert.equal(env.bodyChildren[0].style.backgroundSize, "512px 256px");

  cat1.destroy();
  assert.equal(env.bodyChildren.length, 1);
  cat2.destroy();
  assert.equal(env.bodyChildren.length, 0);
});

test("Touch movement and responsive viewport resize clamp cat inside bounds", () => {
  const env = createDomEnvironment({ dataset: { manual: "true" }, innerWidth: 1000, innerHeight: 800 });
  const cat = new env.window.Oneko({ x: 500, y: 500, size: 32 });

  env.dispatchTouchMove(950, 750);
  env.tickFrames(5);
  assert.ok(parseFloat(env.bodyChildren[0].style.left) > 484);

  env.resizeViewport(360, 640);
  const clampedLeft = parseFloat(env.bodyChildren[0].style.left);
  const clampedTop = parseFloat(env.bodyChildren[0].style.top);
  assert.ok(clampedLeft <= 360 - 32);
  assert.ok(clampedTop <= 640 - 32);
  cat.destroy();
});

test("Respects prefers-reduced-motion and falls back gracefully on broken skin URL", () => {
  const reducedEnv = createDomEnvironment({ reducedMotion: true });
  assert.equal(reducedEnv.bodyChildren.length, 0);

  const errorEnv = createDomEnvironment({
    dataset: { manual: "true" },
    failImageLoad: true,
  });
  const cat = new errorEnv.window.Oneko({ skin: "https://invalid.example/missing.gif" });
  assert.match(errorEnv.bodyChildren[0].style.backgroundImage, /assets\/oneko\.gif/);
  cat.destroy();
});

test("Webring script resolves assets from script origin and ignores invalid query params", () => {
  const webringSource = fs.readFileSync(path.join(repoRoot, "src", "Oneko.Web", "oneko-webring.js"), "utf8");
  const bodyChildren = [];
  const docListeners = new Map();

  const windowObj = {
    innerWidth: 1280,
    innerHeight: 720,
    location: { search: "?catx=notanumber&caty=200" },
    matchMedia: () => ({ matches: false }),
    setInterval: () => 1,
    clearInterval: () => {},
  };
  windowObj.window = windowObj;
  windowObj.AbortController = globalThis.AbortController;
  windowObj.URL = globalThis.URL;
  windowObj.document = {
    currentScript: { src: "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko-webring.js", dataset: {} },
    body: {
      appendChild(el) {
        el.isConnected = true;
        bodyChildren.push(el);
        return el;
      },
    },
    createElement() {
      return { style: {} };
    },
    addEventListener(type, fn) {
      docListeners.set(type, fn);
    },
  };

  vm.runInContext(webringSource, vm.createContext(windowObj));
  assert.equal(bodyChildren.length, 1);
  assert.equal(
    bodyChildren[0].style.backgroundImage,
    'url("https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/assets/oneko.gif")'
  );
  // catx=notanumber should fall back to default 32 -> left=16px; caty=200 -> top=184px
  assert.equal(bodyChildren[0].style.left, "16px");
  assert.equal(bodyChildren[0].style.top, "184px");
});

test("Webring script falls back to CDN URL when document.currentScript is null", () => {
  const webringSource = fs.readFileSync(path.join(repoRoot, "src", "Oneko.Web", "oneko-webring.js"), "utf8");
  const bodyChildren = [];

  const windowObj = {
    innerWidth: 1280,
    innerHeight: 720,
    location: { search: "" },
    matchMedia: () => ({ matches: false }),
    setInterval: () => 1,
    clearInterval: () => {},
  };
  windowObj.window = windowObj;
  windowObj.AbortController = globalThis.AbortController;
  windowObj.URL = globalThis.URL;
  windowObj.document = {
    currentScript: null,
    body: {
      appendChild(el) {
        el.isConnected = true;
        bodyChildren.push(el);
        return el;
      },
    },
    createElement: () => ({ style: {} }),
    addEventListener: () => {},
  };

  vm.runInContext(webringSource, vm.createContext(windowObj));
  assert.equal(
    bodyChildren[0].style.backgroundImage,
    'url("https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/assets/oneko.gif")'
  );
});

test("Removed skins (ginger, midnight) are excluded while remaining skins exist", () => {
  const env = createDomEnvironment({
    scriptSrc: "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js",
    dataset: { manual: "true" },
  });

  const skins = [...env.window.Oneko.skins];
  assert.deepEqual(skins, ["default", "classic", "dog", "tora", "maia", "vaporwave", "tabby-goldtail"]);
  assert.ok(!skins.includes("ginger"));
  assert.ok(!skins.includes("midnight"));

  for (const skin of ["classic", "dog", "tora", "maia", "vaporwave", "tabby-goldtail"]) {
    const file = path.join(repoRoot, "src", "Oneko.Web", "assets", "sprites", `oneko-${skin}.gif`);
    assert.ok(fs.existsSync(file), `Missing sprite file: ${file}`);
  }
  assert.ok(!fs.existsSync(path.join(repoRoot, "src", "Oneko.Web", "assets", "sprites", "oneko-ginger.gif")));
  assert.ok(!fs.existsSync(path.join(repoRoot, "src", "Oneko.Web", "assets", "sprites", "oneko-midnight.gif")));
});
