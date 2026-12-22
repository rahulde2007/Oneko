/* ==========================================================================
   Oneko Demo Website — Floating Pill Navbar Controller (Cloned from ClimateCraft)
   Handles dynamic scroll docking offsets, scroll state, active link state,
   and mobile drawer open/close interactions.
   ========================================================================== */

(() => {
  function initFloatingNavbar() {
    const header = document.querySelector("header.top-nav.rare-floating-nav");
    if (!header) return;

    const navContainer = header.querySelector(".rare-nav-container");
    const navLeft = header.querySelector(".rare-nav-left");
    const navCenter = header.querySelector(".rare-nav-center");
    const navRight = header.querySelector(".rare-nav-right");
    const mobileBtn = document.getElementById("mobile-menu-toggle");
    const mobileDrawer = document.getElementById("rare-mobile-drawer");
    const menuIcon = mobileBtn?.querySelector(".rare-icon-menu");
    const closeIcon = mobileBtn?.querySelector(".rare-icon-close");

    function updateNavOffsets() {
      if (!navContainer || !navLeft || !navRight) return;

      if (window.innerWidth <= 900) {
        navContainer.style.setProperty("--nav-shift-left", "0px");
        navContainer.style.setProperty("--nav-shift-right", "0px");
        return;
      }

      const containerWidth = navContainer.clientWidth;
      const leftWidth = navLeft.offsetWidth;
      const rightWidth = navRight.offsetWidth;
      const gap = 12;
      const currentRightLeft = containerWidth - rightWidth;

      let shiftLeft = 0;
      let shiftRight = 0;

      if (navCenter) {
        const centerWidth = navCenter.offsetWidth;
        const centerLeft = (containerWidth - centerWidth) / 2;
        const centerRight = (containerWidth + centerWidth) / 2;

        const targetLeftRight = centerLeft - gap;
        shiftLeft = Math.max(0, Math.round(targetLeftRight - leftWidth));

        const targetRightLeft = centerRight + gap;
        shiftRight = Math.min(0, Math.round(targetRightLeft - currentRightLeft));
      }

      navContainer.style.setProperty("--nav-shift-left", `${shiftLeft}px`);
      navContainer.style.setProperty("--nav-shift-right", `${shiftRight}px`);
    }

    function setMobileOpen(open) {
      header.classList.toggle("mobile-open", open);
      if (mobileBtn) {
        mobileBtn.setAttribute("aria-expanded", String(open));
        mobileBtn.setAttribute("aria-label", open ? "Close menu" : "Open menu");
      }
      if (mobileDrawer) {
        mobileDrawer.hidden = !open;
      }
      if (menuIcon && closeIcon) {
        menuIcon.style.display = open ? "none" : "block";
        closeIcon.style.display = open ? "block" : "none";
      }
    }

    const desktopLinks = Array.from(header.querySelectorAll(".rare-menu-link"));
    const mobileLinks = Array.from(header.querySelectorAll(".rare-mobile-link"));
    const allNavLinks = [...desktopLinks, ...mobileLinks];

    function setActiveByHref(targetHref) {
      allNavLinks.forEach((link) => {
        const href = link.getAttribute("href") || "";
        link.classList.toggle("active", href === targetHref);
      });
    }

    const initialHash = window.location.hash;
    const matchedInitial = initialHash
      ? desktopLinks.find((link) => link.getAttribute("href") === initialHash)
      : null;

    if (matchedInitial) {
      setActiveByHref(initialHash);
    } else if (desktopLinks[0]) {
      setActiveByHref(desktopLinks[0].getAttribute("href") || "");
    }

    updateNavOffsets();
    document.fonts?.ready?.then?.(updateNavOffsets);
    window.addEventListener("resize", () => {
      updateNavOffsets();
      if (window.innerWidth > 900 && header.classList.contains("mobile-open")) {
        setMobileOpen(false);
      }
    });

    if (typeof ResizeObserver !== "undefined" && navContainer) {
      const observer = new ResizeObserver(updateNavOffsets);
      observer.observe(navContainer);
    }

    let ticking = false;
    function onScroll() {
      if (ticking) return;
      window.requestAnimationFrame(() => {
        const nextScrolled = window.scrollY > 12;
        if (header.classList.contains("scrolled") !== nextScrolled) {
          header.classList.toggle("scrolled", nextScrolled);
        }
        ticking = false;
      });
      ticking = true;
    }

    onScroll();
    window.addEventListener("scroll", onScroll, { passive: true });

    allNavLinks.forEach((link) => {
      link.addEventListener("click", () => {
        const href = link.getAttribute("href") || "";
        if (href) {
          setActiveByHref(href);
        }
      });
    });

    if (mobileBtn && mobileDrawer) {
      mobileBtn.addEventListener("click", () => {
        const isOpen = !header.classList.contains("mobile-open");
        setMobileOpen(isOpen);
      });

      mobileDrawer.querySelectorAll("a").forEach((link) => {
        link.addEventListener("click", () => setMobileOpen(false));
      });

      document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && header.classList.contains("mobile-open")) {
          setMobileOpen(false);
        }
      });
    }
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initFloatingNavbar);
  } else {
    initFloatingNavbar();
  }
})();
