/**
 * Vibe.UI Floating Panels Module
 * Opens a menu's panel above the page and keeps it beside its trigger, so that no scrolling or
 * clipping parent can cut it off.
 */

const GAP = 8;
const VIEWPORT_MARGIN = 8;
const watchedRoots = new WeakSet();

/**
 * Watches a menu for its panel. The panel is lifted and placed as soon as it is in the document,
 * before the browser paints it, so it is never seen in the wrong place while a script call is on
 * its way (on Blazor Server, a round trip).
 * @param {HTMLElement} root - The element that holds the trigger, the panel and the backdrop
 * @param {string} triggerSelector - Finds the trigger among the root's children
 * @param {string} panelSelector - Finds the panel among the root's children
 * @param {string} backdropSelector - Finds the backdrop among the root's children
 */
export function watchFloatingPanel(root, triggerSelector, panelSelector, backdropSelector) {
  if (!root || watchedRoots.has(root)) {
    return;
  }

  let release = null;
  let openPanel = null;

  const update = () => {
    const panel = root.querySelector(`:scope > ${panelSelector}`);
    if (panel === openPanel) {
      return;
    }

    release?.();
    release = null;
    openPanel = panel;

    const trigger = root.querySelector(`:scope > ${triggerSelector}`);
    if (panel && trigger) {
      const backdrop = root.querySelector(`:scope > ${backdropSelector}`);
      release = float(trigger, panel, backdrop);
    }
  };

  new MutationObserver(update).observe(root, { childList: true });
  watchedRoots.add(root);
  update();
}

function float(trigger, panel, backdrop) {
  // The backdrop first: what is shown later is on top.
  raise(backdrop);
  raise(panel);
  panel.setAttribute("data-floating", "");
  place(trigger, panel);

  // Looked at on every frame while the menu is open, because there is no event for all the ways
  // a trigger can move: a scrolling parent, the window, or content that arrives above it.
  let placedFor = situation(trigger, panel);
  let frame = requestAnimationFrame(function follow() {
    // The page can take the whole menu away while it is open, which the root is not told about.
    if (!trigger.isConnected || !panel.isConnected) {
      return;
    }

    if (situation(trigger, panel) !== placedFor) {
      place(trigger, panel);
      placedFor = situation(trigger, panel);
    }

    frame = requestAnimationFrame(follow);
  });

  return () => cancelAnimationFrame(frame);
}

// Everything the position depends on, and the position itself, which a render that writes the
// panel's own style takes away.
function situation(trigger, panel) {
  const { left, top, width, height } = trigger.getBoundingClientRect();
  return [
    left, top, width, height,
    document.documentElement.clientWidth, window.innerHeight,
    panel.offsetWidth, panel.offsetHeight, panel.scrollHeight,
    panel.className, panel.style.left, panel.style.top,
  ].join();
}

function raise(element) {
  // Without the popover API the panel is still fixed, which clears every scrolling parent
  // except one that is also transformed.
  if (!element?.isConnected || typeof element.showPopover !== "function") {
    return;
  }

  element.setAttribute("popover", "manual");
  element.showPopover();
}

function place(trigger, panel) {
  const anchor = trigger.getBoundingClientRect();
  const viewportWidth = document.documentElement.clientWidth;
  const viewportHeight = window.innerHeight;

  // The panel's natural height, without the limit set last time.
  const scrolled = panel.scrollTop;
  panel.style.setProperty("--vibe-floating-max-height", "none");
  // Layout sizes: the opening animation scales what getBoundingClientRect reports.
  const width = panel.offsetWidth;
  const height = panel.offsetHeight;

  const room = {
    top: anchor.top - GAP - VIEWPORT_MARGIN,
    bottom: viewportHeight - anchor.bottom - GAP - VIEWPORT_MARGIN,
    left: anchor.left - GAP - VIEWPORT_MARGIN,
    right: viewportWidth - anchor.right - GAP - VIEWPORT_MARGIN,
  };

  const side = chooseSide(sideOf(panel), room, width, height);
  const align = ["center", "end"].find((name) => panel.classList.contains(`dropdown-${name}`)) ?? "start";
  const vertical = side === "top" || side === "bottom";
  const maxHeight = Math.max(0, vertical ? room[side] : viewportHeight - 2 * VIEWPORT_MARGIN);
  const shownHeight = Math.min(height, maxHeight);

  let left;
  let top;
  if (vertical) {
    left = alignAlong(align, anchor.left, anchor.width, width);
    top = side === "bottom" ? anchor.bottom + GAP : anchor.top - GAP - shownHeight;
  } else {
    left = side === "right" ? anchor.right + GAP : anchor.left - GAP - width;
    top = alignAlong(align, anchor.top, anchor.height, shownHeight);
    top = clamp(top, VIEWPORT_MARGIN, viewportHeight - VIEWPORT_MARGIN - shownHeight);
  }

  left = clamp(left, VIEWPORT_MARGIN, viewportWidth - VIEWPORT_MARGIN - width);

  panel.style.setProperty("--vibe-floating-max-height", `${maxHeight}px`);
  panel.style.left = `${left}px`;
  panel.style.top = `${top}px`;
  panel.scrollTop = scrolled;
}

function sideOf(panel) {
  return ["top", "left", "right"].find((name) => panel.classList.contains(`dropdown-${name}`)) ?? "bottom";
}

// The side asked for, unless the panel does not fit there and the opposite side has more room.
function chooseSide(side, room, width, height) {
  const opposite = { top: "bottom", bottom: "top", left: "right", right: "left" }[side];
  const needed = side === "top" || side === "bottom" ? height : width;
  return room[side] < needed && room[opposite] > room[side] ? opposite : side;
}

function alignAlong(align, start, length, size) {
  if (align === "end") return start + length - size;
  if (align === "center") return start + (length - size) / 2;
  return start;
}

// The lower limit wins, so a panel larger than the viewport shows its beginning.
function clamp(value, min, max) {
  return Math.max(min, Math.min(value, max));
}
