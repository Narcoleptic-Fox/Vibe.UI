/**
 * Vibe.UI DOM Utilities Module
 * CSP-safe DOM operations for Blazor components
 */

const initializedGridNavigationGuards = new WeakSet();
const initializedExpandedKeyGuards = new WeakSet();
const initializedOptionKeyGuards = new WeakSet();
const listScrollStates = new WeakMap();
const initializedKeyGuards = new WeakSet();
const initializedTreeNavigations = new WeakSet();
let holdsFieldsDuringPress = false;

/**
 * Gets the bounding client rect for an element by ID
 * @param {string} elementId - The element ID
 * @returns {DOMRect|null} The bounding rect or null if not found
 */
export function getBoundingRect(elementId) {
  const element = document.getElementById(elementId);
  if (!element) return null;
  return element.getBoundingClientRect();
}

/**
 * Gets the bounding client rect for an element's parent
 * @param {string} elementId - The element ID
 * @returns {DOMRect|null} The parent's bounding rect or null if not found
 */
export function getParentBoundingRect(elementId) {
  const element = document.getElementById(elementId);
  if (!element || !element.parentElement) return null;
  return element.parentElement.getBoundingClientRect();
}

/**
 * Focuses an element by ID
 * @param {string} elementId - The element ID
 */
export function focusElement(elementId) {
  return new Promise((resolve) => {
    requestAnimationFrame(() => {
      const element = document.getElementById(elementId);
      if (!element) {
        resolve(false);
        return;
      }

      // A grid cell that is no longer the roving tab stop was the target of an earlier move;
      // focusing it now would pull focus back from the day the keyboard has moved on to.
      if (isStaleGridCell(element)) {
        resolve(false);
        return;
      }

      focusInPlace(element);
      resolve(document.activeElement === element);
    });
  });
}

// Leaves the page where it is, but shows the element in a panel that is too tall for the window
// and scrolls by itself.
function focusInPlace(element) {
  element.focus({ preventScroll: true });
  if (element.closest("[data-floating]")) {
    element.scrollIntoView({ behavior: "instant", block: "nearest", inline: "nearest" });
  }
}

function isStaleGridCell(element) {
  return (
    element.getAttribute("role") === "gridcell" &&
    element.getAttribute("tabindex") !== "0"
  );
}

/**
 * Prevents browser scrolling for arrow keys handled by an ARIA gridcell, and keeps focus on
 * the grid's roving tab stop while the component's own focus call is on its way.
 *
 * A key that moves to another month re-renders the grid, which removes the focused cell and
 * leaves focus on the body until the component's focus call arrives; on a slow device or
 * circuit, further keys in that window scroll the page and never reach the picker. A key
 * within the month leaves focus on the previous day for the same window. In both cases the
 * new tab stop (tabindex="0") is already in the DOM, so focus moves to it as soon as the
 * render lands.
 * @param {HTMLElement} gridElement - The grid container
 */
export function initializeGridNavigationGuard(gridElement) {
  if (!gridElement || initializedGridNavigationGuards.has(gridElement)) {
    return;
  }

  // The scope that holds the one tab stop: the popup, which can hold more than one grid.
  const scope = gridElement.closest('[role="dialog"]') ?? gridElement;
  let lastFocusedCell = null;

  gridElement.addEventListener("focusin", (event) => {
    const target = event.target;
    lastFocusedCell =
      target instanceof Element && target.getAttribute("role") === "gridcell"
        ? target
        : null;
  });

  new MutationObserver(() => {
    const active = document.activeElement;
    const focusWasRemoved =
      lastFocusedCell !== null &&
      !lastFocusedCell.isConnected &&
      (active === null || active === document.body);
    const focusIsOnStaleCell =
      active instanceof Element &&
      scope.contains(active) &&
      isStaleGridCell(active);

    if (!focusWasRemoved && !focusIsOnStaleCell) {
      return;
    }

    const tabStop = scope.querySelector('[role="gridcell"][tabindex="0"]');
    if (tabStop && tabStop !== active) {
      focusInPlace(tabStop);
    }
  }).observe(gridElement, {
    subtree: true,
    childList: true,
    attributes: true,
    attributeFilter: ["tabindex"],
  });

  gridElement.addEventListener("keydown", (event) => {
    const target = event.target;
    const isGridCell =
      target instanceof Element && target.getAttribute("role") === "gridcell";
    const isNavigationKey =
      event.key === "ArrowLeft" ||
      event.key === "ArrowRight" ||
      event.key === "ArrowUp" ||
      event.key === "ArrowDown";

    if (isGridCell && isNavigationKey) {
      event.preventDefault();
    }
  });

  initializedGridNavigationGuards.add(gridElement);
}

/**
 * Prevents the browser default for Enter/ArrowUp/ArrowDown while a combobox-style
 * control is expanded, so those keys drive the popup instead of submitting a form
 * or moving the caret. CSP-safe replacement for an inline onkeydown attribute.
 * @param {HTMLElement} element - The input element whose aria-expanded is read
 */
export function initializeExpandedKeyGuard(element) {
  if (!element || initializedExpandedKeyGuards.has(element)) {
    return;
  }

  element.addEventListener("keydown", (event) => {
    const isNavigationKey =
      event.key === "Enter" ||
      event.key === "ArrowDown" ||
      event.key === "ArrowUp";

    if (isNavigationKey && element.getAttribute("aria-expanded") === "true") {
      event.preventDefault();
    }
  });

  initializedExpandedKeyGuards.add(element);
}

/**
 * Keeps Enter in a combobox from also submitting the form around it when the key is the
 * control's own. The key still reaches the component.
 * @param {HTMLElement} input - The combobox's text box
 * @param {boolean} ownsEnter - True when Enter always acts on the control, false when it does so
 * only while an option is highlighted in the open list
 */
export function initializeOptionKeyGuard(input, ownsEnter) {
  if (!input || initializedOptionKeyGuards.has(input)) {
    return;
  }

  input.addEventListener("keydown", (event) => {
    // During text composition Enter accepts the composed text, and submits nothing.
    if (event.key !== "Enter" || event.isComposing) return;

    const picksAnOption =
      input.getAttribute("aria-expanded") === "true" &&
      (Boolean(input.getAttribute("aria-activedescendant")) ||
        input.hasAttribute("data-option-highlighted"));

    if (ownsEnter || picksAnOption) {
      event.preventDefault();
    }
  });

  initializedOptionKeyGuards.add(input);
}

/**
 * Keeps form fields from changing height while a mouse button or finger is down.
 *
 * Pressing on something takes focus from the field being edited, and the form judges that field
 * there and then. Its message comes or goes, everything below moves, and the button is no longer
 * under the pointer when it is released, so the browser reports no click. The fields keep the
 * height they had until the click is over; a message that arrives meanwhile hangs over the edge.
 *
 * Listens on the document once, however many fields ask.
 */
export function holdFieldsDuringPress() {
  if (holdsFieldsDuringPress) {
    return;
  }

  holdsFieldsDuringPress = true;
  let held = [];

  const letGo = () => {
    for (const { field, height, alignContent } of held) {
      field.style.height = height;
      field.style.alignContent = alignContent;
    }
    held = [];
  };

  // Mouse events and not pointer events: on a touch screen focus moves at the mousedown the
  // browser sends after the finger has left, just before its mouseup and click.
  window.addEventListener(
    "mousedown",
    () => {
      letGo();
      if (!document.activeElement?.closest(".form-field-container")) {
        return;
      }

      // Every field, because one field's value can decide another's message. All are measured
      // before any is changed, so the page is laid out once.
      held = Array.from(document.querySelectorAll(".form-field-container"), (field) => ({
        field,
        size: field.getBoundingClientRect().height,
        height: field.style.height,
        alignContent: field.style.alignContent,
      }));
      for (const { field, size } of held) {
        field.style.height = `${size}px`;
        field.style.alignContent = "start";
      }
    },
    true,
  );

  // The click is sent right after mouseup, from the same task, so a timer comes after both.
  window.addEventListener("mouseup", () => setTimeout(letGo, 0), true);

  // A drag ends the press without a mouseup.
  window.addEventListener("dragstart", letGo, true);
  window.addEventListener("blur", letGo);
}

/**
 * Scrolls an element into view
 * @param {string} elementId - The element ID
 * @param {object} options - ScrollIntoView options
 */
export function scrollIntoView(
  elementId,
  options = { behavior: "smooth", block: "nearest" },
) {
  const element = document.getElementById(elementId);
  if (element) element.scrollIntoView(options);
}

/**
 * Scrolls a listbox so that the option named by a combobox's aria-activedescendant is visible.
 *
 * A virtualized list may not have drawn that option yet, and may drop it again while it corrects
 * its idea of how tall the options are. So the list is watched until the option has stayed put:
 * each time it is missing the list moves closer to where it belongs, and each time it arrives
 * aria-activedescendant is set again, because an id that matched nothing when it was set may
 * never be announced.
 * @param {HTMLElement} input - The combobox that holds focus
 * @param {string} listId - The ID of the scrolling listbox
 * @param {string} optionId - The ID of the option to show
 * @param {number} index - The option's position in the whole list, from 0
 * @param {number} count - How many options the list holds, drawn or not
 */
export function revealListOption(input, listId, optionId, index, count) {
  const list = document.getElementById(listId);
  if (!input || !list) return;

  const state = getListScrollState(list);
  state.stopReveal?.();
  state.ignoreHover = true;

  const showIfDrawn = () => {
    const option = document.getElementById(optionId);
    option?.scrollIntoView({ behavior: "auto", block: "nearest" });
    return option !== null;
  };

  let missing = !showIfDrawn();
  let movesLeft = 20;
  let settled = 0;

  const observer = new MutationObserver(() => {
    // The highlight has moved on, or the list was filtered, so this option is not wanted.
    if (input.getAttribute("aria-activedescendant") !== optionId) {
      stop();
    } else if (showIfDrawn()) {
      if (missing) {
        missing = false;
        input.removeAttribute("aria-activedescendant");
        input.setAttribute("aria-activedescendant", optionId);
      }
      settle();
    } else {
      missing = true;
      clearTimeout(settled);
      if (movesLeft-- > 0) scrollTowardOption(list, index, count);
      else stop();
    }
  });
  const settle = () => {
    clearTimeout(settled);
    settled = setTimeout(stop, 300);
  };
  const stop = () => {
    clearTimeout(settled);
    observer.disconnect();
    takeoverEvents.forEach((name) => list.removeEventListener(name, stop));
    state.stopReveal = null;
  };

  // Someone scrolling the list themselves must not be pulled back.
  const takeoverEvents = ["wheel", "pointerdown", "touchstart"];
  takeoverEvents.forEach((name) =>
    list.addEventListener(name, stop, { passive: true }),
  );
  observer.observe(list, { subtree: true, childList: true });
  state.stopReveal = stop;

  if (missing) scrollTowardOption(list, index, count);
  else settle();
}

/**
 * Scrolls a virtualized list to about where an option it has not drawn will be, measured from the
 * nearest option it has drawn.
 */
function scrollTowardOption(list, index, count) {
  const drawn = list.querySelectorAll("[aria-posinset]");
  if (drawn.length === 0) {
    list.scrollTop = (list.scrollHeight / count) * index;
    return;
  }

  const position = (option) => Number(option.getAttribute("aria-posinset")) - 1;
  const first = drawn[0];
  const last = drawn[drawn.length - 1];
  const top = first.getBoundingClientRect().top;
  const rowHeight =
    (last.getBoundingClientRect().bottom - top) / drawn.length;
  const nearest = index < position(first) ? first : last;
  list.scrollTop +=
    nearest.getBoundingClientRect().top -
    list.getBoundingClientRect().top +
    (index - position(nearest)) * rowHeight;
}

/**
 * Scrolling a list under a pointer that is not moving makes the browser report that the pointer
 * is over a new option, which would take the highlight away from the keyboard. Those events are
 * stopped here until the pointer really moves.
 */
function getListScrollState(list) {
  let state = listScrollStates.get(list);
  if (state) return state;

  state = { stopReveal: null, ignoreHover: false, x: null, y: null };
  listScrollStates.set(list, state);

  const onPointer = (event) => {
    const moved =
      state.x !== null &&
      (event.screenX !== state.x || event.screenY !== state.y);
    state.x = event.screenX;
    state.y = event.screenY;

    if (moved) state.ignoreHover = false;
    if (state.ignoreHover && event.type === "mouseover") {
      event.stopPropagation();
    }
  };

  list.addEventListener("mousemove", onPointer, true);
  list.addEventListener("mouseover", onPointer, true);
  return state;
}

/**
 * Gets the scroll position of an element
 * @param {string} elementId - The element ID
 * @returns {object|null} {scrollTop, scrollLeft} or null
 */
export function getScrollPosition(elementId) {
  const element = document.getElementById(elementId);
  if (!element) return null;
  return { scrollTop: element.scrollTop, scrollLeft: element.scrollLeft };
}

/**
 * Sets the scroll position of an element
 * @param {string} elementId - The element ID
 * @param {number} top - Scroll top position
 * @param {number} left - Scroll left position
 */
export function setScrollPosition(elementId, top, left) {
  const element = document.getElementById(elementId);
  if (element) {
    element.scrollTop = top;
    element.scrollLeft = left;
  }
}

/**
 * Stops the browser's own action (scrolling the page) for keys a widget handles itself, on the
 * widget's focusable parts only. Other keys, Tab above all, and shortcuts keep their action.
 * @param {HTMLElement} root - The widget
 * @param {string} selector - Which elements in it, or the root itself, handle the keys
 * @param {string[]} keys - KeyboardEvent.key values
 */
export function initializeKeyGuard(root, selector, keys) {
  if (!root || initializedKeyGuards.has(root)) {
    return;
  }

  root.addEventListener("keydown", (event) => {
    const hasModifier = event.ctrlKey || event.metaKey || event.altKey;
    if (!hasModifier && keys.includes(event.key) && event.target.matches(selector)) {
      event.preventDefault();
    }
  });

  initializedKeyGuards.add(root);
}

/**
 * Moves focus between the visible items of a tree with ArrowUp, ArrowDown, Home and End, and
 * with ArrowLeft from an item to its parent and ArrowRight from an open item to its first child.
 * Opening and closing items stays with the component.
 * @param {HTMLElement} tree - The role="tree" element
 */
export function initializeTreeNavigation(tree) {
  if (!tree || initializedTreeNavigations.has(tree)) {
    return;
  }

  tree.addEventListener("keydown", (event) => {
    const item = event.target;
    if (item.getAttribute("role") !== "treeitem") return;
    if (event.ctrlKey || event.metaKey || event.altKey) return;

    const items = Array.from(
      tree.querySelectorAll('[role="treeitem"]:not([aria-disabled="true"])'),
    ).filter((candidate) => !candidate.parentElement.closest("[hidden]"));
    const index = items.indexOf(item);
    const expanded = item.getAttribute("aria-expanded");
    let target;

    switch (event.key) {
      case "ArrowDown":
        target = items[index + 1];
        break;
      case "ArrowUp":
        target = items[index - 1];
        break;
      case "Home":
        target = items[0];
        break;
      case "End":
        target = items[items.length - 1];
        break;
      case "ArrowRight":
        target = expanded === "true" ? items.find((other) => other !== item && item.contains(other)) : null;
        break;
      case "ArrowLeft":
        target = expanded === "true" ? null : item.parentElement.closest('[role="treeitem"]');
        break;
      case " ":
        break;
      default:
        return;
    }

    event.preventDefault();
    target?.focus();
  });

  initializedTreeNavigations.add(tree);
}

/**
 * Ties a tooltip to the control inside its trigger, which is what takes focus and what a screen
 * reader reads.
 * @param {HTMLElement} trigger - The element around the trigger content
 * @param {string} tooltipId - The tooltip's id
 * @returns {boolean} False when the content has no control, so the trigger itself must take focus
 */
export function describeTriggerControl(trigger, tooltipId) {
  const control = trigger?.querySelector(
    'a[href], button, input, select, textarea, [tabindex]:not([tabindex="-1"])',
  );
  if (!control) {
    return false;
  }

  const ids = (control.getAttribute("aria-describedby") ?? "").split(/\s+/).filter(Boolean);
  if (!ids.includes(tooltipId)) {
    control.setAttribute("aria-describedby", [...ids, tooltipId].join(" "));
  }
  return true;
}

/**
 * Sets a checkbox's indeterminate state, which HTML has no attribute for.
 * @param {HTMLInputElement} checkbox - The checkbox
 * @param {boolean} indeterminate - Whether it is partly selected
 */
export function setIndeterminate(checkbox, indeterminate) {
  if (checkbox) {
    checkbox.indeterminate = indeterminate;
  }
}

// Export for global access (fallback)
window.VibeDom = {
  getBoundingRect,
  getParentBoundingRect,
  focusElement,
  initializeGridNavigationGuard,
  initializeOptionKeyGuard,
  scrollIntoView,
  revealListOption,
  getScrollPosition,
  setScrollPosition,
};
