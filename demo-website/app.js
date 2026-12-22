(function () {
  "use strict";

  const CDN_SCRIPT_URL = "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/oneko.js";
  const SKINS = [
    { id: "classic", label: "Classic", file: "assets/sprites/oneko-classic.gif" },
    { id: "dog", label: "Dog", file: "assets/sprites/oneko-dog.gif" },
    { id: "tora", label: "Tora", file: "assets/sprites/oneko-tora.gif" },
    { id: "maia", label: "Maia", file: "assets/sprites/oneko-maia.gif" },
    { id: "vaporwave", label: "Vaporwave", file: "assets/sprites/oneko-vaporwave.gif" },
    { id: "tabby-goldtail", label: "Tabby Goldtail", file: "assets/sprites/oneko-tabby-goldtail.gif" },
  ];

  const isLocalDemoSite = location.pathname.indexOf("/demo-website") !== -1;
  const isRootHost = location.pathname === "/" || location.pathname === "/index.html";
  const webBase = isLocalDemoSite
    ? "../src/Oneko.Web/"
    : (isRootHost ? "./src/Oneko.Web/" : "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/src/Oneko.Web/");

  // Theme initialization
  const themeToggle = document.getElementById("themeToggle");
  let savedTheme = null;
  try {
    savedTheme = localStorage.getItem("oneko_demo_theme");
  } catch (_) {
    // Ignore storage failures.
  }
  const prefersLight = window.matchMedia && window.matchMedia("(prefers-color-scheme: light)").matches;
  applyTheme(savedTheme || (prefersLight ? "light" : "dark"));

  themeToggle.addEventListener("click", () => {
    const next = document.documentElement.getAttribute("data-theme") === "light" ? "dark" : "light";
    applyTheme(next);
    try {
      localStorage.setItem("oneko_demo_theme", next);
    } catch (_) {
      // Ignore storage failures.
    }
  });

  function applyTheme(theme) {
    document.documentElement.setAttribute("data-theme", theme);
    themeToggle.textContent = theme === "light" ? "Dark Mode" : "Light Mode";
  }

  // Logo & favicon fallback for standalone hosting
  if (!isLocalDemoSite && !isRootHost) {
    const cdnIcon = "https://cdn.jsdelivr.net/gh/rahulde2007/Oneko@main/assets/icon.png";
    document.getElementById("headerLogo").src = cdnIcon;
    document.getElementById("heroLogo").src = cdnIcon;
    const favicon = document.querySelector('link[rel="icon"]');
    if (favicon) favicon.href = cdnIcon;
  }

  // State
  let mainCat = null;
  const extraCats = [];
  let activeSkin = "classic";
  let isPaused = false;
  let followCursor = true;

  const skinGrid = document.getElementById("skinGrid");
  const speedSlider = document.getElementById("speedSlider");
  const speedValue = document.getElementById("speedValue");
  const sizeSlider = document.getElementById("sizeSlider");
  const sizeValue = document.getElementById("sizeValue");
  const pauseBtn = document.getElementById("pauseBtn");
  const followBtn = document.getElementById("followBtn");
  const resetPosBtn = document.getElementById("resetPosBtn");
  const spawnCatBtn = document.getElementById("spawnCatBtn");
  const clearCatsBtn = document.getElementById("clearCatsBtn");
  const playgroundStatus = document.getElementById("playgroundStatus");

  const embedSkin = document.getElementById("embedSkin");
  const embedSpeed = document.getElementById("embedSpeed");
  const embedSize = document.getElementById("embedSize");
  const embedMode = document.getElementById("embedMode");
  const embedCodeOutput = document.getElementById("embedCodeOutput");
  const copyEmbedBtn = document.getElementById("copyEmbedBtn");
  const previewEmbedBtn = document.getElementById("previewEmbedBtn");
  const embedStatus = document.getElementById("embedStatus");

  // Populate skins grid and embed dropdown
  SKINS.forEach((skin) => {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "skin-btn";
    btn.dataset.skinId = skin.id;
    btn.setAttribute("aria-pressed", skin.id === activeSkin ? "true" : "false");

    const sprite = document.createElement("div");
    sprite.className = "skin-sprite";
    sprite.style.backgroundImage = `url("${webBase}${skin.file}")`;

    const label = document.createElement("span");
    label.className = "skin-name";
    label.textContent = skin.label;

    btn.appendChild(sprite);
    btn.appendChild(label);
    btn.addEventListener("click", () => selectSkin(skin.id));
    skinGrid.appendChild(btn);

    const opt = document.createElement("option");
    opt.value = skin.id;
    opt.textContent = skin.label;
    embedSkin.appendChild(opt);
  });

  function setStatus(el, text) {
    el.textContent = text;
  }

  function selectSkin(skinId) {
    activeSkin = skinId;
    skinGrid.querySelectorAll(".skin-btn").forEach((b) => {
      b.setAttribute("aria-pressed", b.dataset.skinId === skinId ? "true" : "false");
    });
    mainCat?.setSkin(skinId);
    embedSkin.value = skinId;
    updateEmbedCode();
    setStatus(playgroundStatus, `Active skin: ${skinId}`);
  }

  speedSlider.addEventListener("input", () => {
    const speed = Number(speedSlider.value);
    speedValue.textContent = `${speed} px/tick`;
    mainCat?.setSpeed(speed);
  });

  sizeSlider.addEventListener("input", () => {
    const size = Number(sizeSlider.value);
    sizeValue.textContent = `${size} px`;
    mainCat?.setSize(size);
  });

  pauseBtn.addEventListener("click", () => {
    if (!mainCat) return;
    isPaused = !isPaused;
    if (isPaused) {
      mainCat.pause();
      pauseBtn.textContent = "Resume Cat";
      setStatus(playgroundStatus, "Cat paused.");
    } else {
      mainCat.resume();
      pauseBtn.textContent = "Pause Cat";
      setStatus(playgroundStatus, "Cat resumed.");
    }
  });

  followBtn.addEventListener("click", () => {
    if (!mainCat) return;
    followCursor = !followCursor;
    mainCat.setFollowCursor(followCursor);
    followBtn.setAttribute("aria-pressed", String(followCursor));
    followBtn.textContent = followCursor ? "Follow Cursor: On" : "Follow Cursor: Off";
    setStatus(playgroundStatus, followCursor ? "Following cursor." : "Cursor following disabled (cat will idle).");
  });

  resetPosBtn.addEventListener("click", () => {
    const x = Math.round(window.innerWidth / 2);
    const y = 160;
    mainCat?.moveTo(x, y);
    setStatus(playgroundStatus, `Reset cat position to (${x}, ${y}).`);
  });

  spawnCatBtn.addEventListener("click", () => {
    if (typeof window.Oneko !== "function") return;
    const pick = SKINS[(extraCats.length + 2) % SKINS.length];
    const extra = new window.Oneko({
      skin: pick.id,
      speed: 8 + (extraCats.length % 5) * 2,
      size: 32,
      x: Math.min(window.innerWidth - 40, 80 + extraCats.length * 48),
      y: 120,
      persistPosition: false,
    });
    extraCats.push(extra);
    setStatus(playgroundStatus, `Spawned ${pick.label} (${extraCats.length} extra cat${extraCats.length === 1 ? "" : "s"}).`);
  });

  clearCatsBtn.addEventListener("click", () => {
    while (extraCats.length > 0) {
      extraCats.pop().destroy();
    }
    setStatus(playgroundStatus, "Removed all extra cats.");
  });

  // Embed Code Generator
  function buildEmbedSnippet() {
    const skin = embedSkin.value || "classic";
    const speed = Math.max(1, Number(embedSpeed.value) || 10);
    const size = Math.max(16, Number(embedSize.value) || 32);
    const mode = embedMode.value;

    if (mode === "api") {
      return [
        `<script src="${CDN_SCRIPT_URL}" data-manual="true"><\/script>`,
        `<script>`,
        `  const myCat = new Oneko({`,
        `    skin: "${skin}",`,
        `    speed: ${speed},`,
        `    size: ${size},`,
        `    followCursor: true`,
        `  });`,
        `<\/script>`,
      ].join("\n");
    }

    return [
      `<script`,
      `  src="${CDN_SCRIPT_URL}"`,
      `  data-skin="${skin}"`,
      `  data-speed="${speed}"`,
      `  data-size="${size}"`,
      `><\/script>`,
    ].join("\n");
  }

  function updateEmbedCode() {
    embedCodeOutput.textContent = buildEmbedSnippet();
  }

  [embedSkin, embedSpeed, embedSize, embedMode].forEach((el) => {
    el.addEventListener("input", updateEmbedCode);
    el.addEventListener("change", updateEmbedCode);
  });

  copyEmbedBtn.addEventListener("click", async () => {
    const code = buildEmbedSnippet();
    try {
      await navigator.clipboard.writeText(code);
      setStatus(embedStatus, "Embed code copied to clipboard!");
    } catch (_) {
      setStatus(embedStatus, "Select and copy the snippet above.");
    }
  });

  previewEmbedBtn.addEventListener("click", () => {
    const skin = embedSkin.value || "classic";
    const speed = Math.max(1, Number(embedSpeed.value) || 10);
    const size = Math.max(16, Number(embedSize.value) || 32);

    speedSlider.value = String(Math.min(24, Math.max(4, speed)));
    speedValue.textContent = `${speed} px/tick`;
    sizeSlider.value = String(Math.min(96, Math.max(16, size)));
    sizeValue.textContent = `${size} px`;

    selectSkin(skin);
    mainCat?.setSpeed(speed);
    mainCat?.setSize(size);
    setStatus(embedStatus, `Previewing ${skin} (${size}px, speed ${speed}) on your live cat!`);
  });

  function initMainCat() {
    if (mainCat || typeof window.Oneko !== "function") return;
    mainCat = new window.Oneko({
      skin: activeSkin,
      speed: Number(speedSlider.value),
      size: Number(sizeSlider.value),
      x: Math.round(window.innerWidth * 0.72),
      y: 160,
      followCursor: true,
      persistPosition: false,
    });
    if (window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      setStatus(playgroundStatus, "Reduced motion is enabled in your browser; cat animation is paused.");
    }
  }

  updateEmbedCode();

  if (typeof window.Oneko === "function") {
    initMainCat();
  } else {
    window.addEventListener("oneko:ready", initMainCat, { once: true });
  }
})();
