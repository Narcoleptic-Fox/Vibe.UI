/**
 * Vibe.UI Floating Panels Module
 * Opens a panel (a menu, a list, a calendar) above the page and keeps it beside its trigger, so
 * that no scrolling or clipping parent can cut it off.
 */

const VIEWPORT_MARGIN = 8;
const watchedRoots = new WeakSet();

/**
 * Watches a component for its panel. The panel is lifted and placed as soon as it is in the
 * document, before the browser paints it, so it is never seen in the wrong place while a script
 * call is on its way (on Blazor Server, a round trip).
 * @param {HTMLElement} root - The element that holds the trigger, the panel and the backdrop
 * @param {string} triggerSelector - Finds the trigger among the root's children
 * @param {string} panelSelector - Finds the panel among the root's children
 * @param {string|null} backdropSelector - Finds the backdrop among the root's children, if any
 * @param {number} gap - The space between the trigger and the panel, in pixels
 * @param {boolean} matchWidth - Whether the panel is as wide as the trigger
 * @param {boolean} staysInDocument - Whether the panel is hidden by a class, not taken away. The
 *   selector then has to match it only while it is shown.
 */
export function watchFloatingPanel(
  root,
  triggerSelector,
  panelSelector,
  backdropSelector = null,
  gap = 8,
  matchWidth = false,
  staysInDocument = false,
) {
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
      const backdrop = backdropSelector && root.querySelector(`:scope > ${backdropSelector}`);
      release = float(trigger, panel, backdrop, gap, matchWidth);
    }
  };

  new MutationObserver(update).observe(
    root,
    staysInDocument ? { childList: true, subtree: true, attributeFilter: ["class"] } : { childList: true },
  );
  watchedRoots.add(root);
  update();
}

function float(trigger, panel, backdrop, gap, matchWidth) {
  // The backdrop first: what is shown later is on top.
  raise(backdrop);
  raise(panel);
  panel.setAttribute("data-floating", "");
  place(trigger, panel, gap, matchWidth);

  // Looked at on every frame while the panel is open, because there is no event for all the ways
  // a trigger can move: a scrolling parent, the window, or content that arrives above it.
  let placedFor = situation(trigger, panel);
  let frame = requestAnimationFrame(function follow() {
    // The page can take the whole component away while the panel is open, and the root is not told.
    if (!trigger.isConnected || !panel.isConnected) {
      return;
    }

    if (situation(trigger, panel) !== placedFor) {
      place(trigger, panel, gap, matchWidth);
      placedFor = situation(trigger, panel);
    }

    frame = requestAnimationFrame(follow);
  });

  return () => {
    cancelAnimationFrame(frame);
    // Still there when it was hidden and not taken away: it gives up its place above the page.
    if (panel.isConnected) {
      panel.removeAttribute("popover");
      panel.removeAttribute("data-floating");
    }
  };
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

function place(trigger, panel, gap, matchWidth) {
  const anchor = trigger.getBoundingClientRect();
  const heightBefore = panel.offsetHeight;
  const viewportWidth = document.documentElement.clientWidth;
  const viewportHeight = window.innerHeight;

  if (matchWidth) {
    panel.style.width = `${anchor.width}px`;
  }

  // The panel's natural height, without the limit set last time. "initial" and not removed: a
  // panel inside another one would then take over the outer one's limit.
  const scrolled = panel.scrollTop;
  panel.style.setProperty("--vibe-floating-max-height", "initial");
  // Layout sizes: the opening animation scales what getBoundingClientRect reports.
  const width = panel.offsetWidth;
  const height = panel.offsetHeight;

  const room = {
    top: anchor.top - gap - VIEWPORT_MARGIN,
    bottom: viewportHeight - anchor.bottom - gap - VIEWPORT_MARGIN,
    left: anchor.left - gap - VIEWPORT_MARGIN,
    right: viewportWidth - anchor.right - gap - VIEWPORT_MARGIN,
  };

  const side = chooseSide(placement(panel, ["top", "left", "right"]) ?? "bottom", room, width, height);
  const align = placement(panel, ["center", "end"]) ?? "start";
  const vertical = side === "top" || side === "bottom";
  const maxHeight = Math.max(0, vertical ? room[side] : viewportHeight - 2 * VIEWPORT_MARGIN);
  const shownHeight = Math.min(height, maxHeight);

  let left;
  let top;
  if (vertical) {
    left = alignAlong(align, anchor.left, anchor.width, width);
    top = side === "bottom" ? anchor.bottom + gap : anchor.top - gap - shownHeight;
  } else {
    left = side === "right" ? anchor.right + gap : anchor.left - gap - width;
    top = alignAlong(align, anchor.top, anchor.height, shownHeight);
    top = clamp(top, VIEWPORT_MARGIN, viewportHeight - VIEWPORT_MARGIN - shownHeight);
  }

  left = clamp(left, VIEWPORT_MARGIN, viewportWidth - VIEWPORT_MARGIN - width);

  panel.style.setProperty("--vibe-floating-max-height", `${maxHeight}px`);
  panel.style.left = `${left}px`;
  panel.style.top = `${top}px`;
  // For an arrow: which edge it is on, and where along it the middle of the trigger is.
  panel.setAttribute("data-side", side);
  panel.style.setProperty(
    "--vibe-floating-arrow",
    `${vertical ? anchor.left + anchor.width / 2 - left : anchor.top + anchor.height / 2 - top}px`,
  );
  // Only if it moved: setting it at all would stop a scroll that is under way.
  if (panel.scrollTop !== scrolled) {
    panel.scrollTop = scrolled;
  }

  // A panel that gets shorter, as when the window does, must not hide the item in use.
  if (panel.offsetHeight < heightBefore && panel.contains(document.activeElement)) {
    document.activeElement.scrollIntoView({ behavior: "instant", block: "nearest" });
  }
}

// The placement a panel asks for by its class. Without one it opens below, from the left.
function placement(panel, names) {
  return names.find((name) =>
    ["dropdown", "popover", "hovercard", "tooltip"].some((kind) => panel.classList.contains(`${kind}-${name}`)),
  );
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
