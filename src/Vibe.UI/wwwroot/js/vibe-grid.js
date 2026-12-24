/**
 * Vibe.UI Grid Module
 * Column widths the user can change, and the scroll position of a grid with a fixed header.
 *
 * The table is QuickGrid's and Blazor renders it, so nothing is added to it. The handles go in
 * a layer of their own that Blazor renders empty, and what is written on the table is an inline
 * width and a data attribute, neither of which QuickGrid renders and so neither of which it
 * undoes.
 */

const minWidth = 48;
const maxWidth = 2000;
const keyboardStep = 10;

/** Scrolls a grid's box back to its first row. */
export function scrollToTop(box) {
  if (box) box.scrollTop = 0;
}

/**
 * Puts a handle on the edge of each column of the table in a box. A handle is dragged, or
 * moved with the arrow keys; Home makes its column as narrow as it goes, and Enter or a double
 * click gives every column back the width the browser would choose.
 * @param {HTMLElement} box - The element that holds the table and scrolls
 * @param {HTMLElement} layer - An empty element, before the table, to hold the handles
 * @param {string} label - A handle's name, with {0} where the column's title goes
 * @returns {{ setLabel(label: string): void, dispose(): void }}
 */
export function enableColumnResizing(box, layer, label) {
  const table = box?.querySelector("table");
  if (!table?.tHead || !layer) return null;

  // The width of each column, once a user has changed any. Kept by header cell, so a column
  // that is taken away takes its width with it.
  const widths = new Map();
  const handles = new Map();
  let drag = null;
  let frame = 0;

  // The columns too, not the table alone: it stays as wide while they share it out anew.
  const sized = new ResizeObserver(() => schedule());

  const headers = () => [...(table.tHead.rows[0]?.cells ?? [])];
  const isRightToLeft = () => getComputedStyle(table).direction === "rtl";
  const clamp = (width) =>
    Math.round(Math.min(maxWidth, Math.max(minWidth, width)));

  const write = () => {
    let total = 0;
    for (const [cell, width] of widths) {
      cell.style.width = `${width}px`;
      total += width;
    }
    // Fixed layout, so that a column is as wide as it is told and not as wide as its text, and
    // a width for the table, so that the other columns do not share out what one gave up.
    table.style.width = `${total}px`;
    table.setAttribute("data-resized", "");
  };

  const reset = () => {
    for (const cell of widths.keys()) cell.style.width = "";
    widths.clear();
    table.style.width = "";
    table.removeAttribute("data-resized");
  };

  // Every column gets a width of its own the first time any is changed, and again when columns
  // came or went since. What is measured is what is on screen, so nothing jumps.
  const freeze = () => {
    const current = headers();
    for (const cell of [...widths.keys()]) {
      if (!current.includes(cell)) widths.delete(cell);
    }

    const missing = current.filter((cell) => !widths.has(cell));
    if (missing.length > 0) {
      // A column that arrives in a fixed table has no width to measure until it is let go.
      table.style.width = "";
      table.removeAttribute("data-resized");
      const measured = missing.map((cell) =>
        clamp(cell.getBoundingClientRect().width),
      );
      missing.forEach((cell, index) => widths.set(cell, measured[index]));
    }

    write();
  };

  const setWidth = (cell, width) => {
    freeze();
    widths.set(cell, clamp(width));
    write();
    place();
  };

  const place = () => {
    const rightToLeft = isRightToLeft();
    const origin = layer.getBoundingClientRect();
    const current = headers();

    for (const [cell, handle] of [...handles]) {
      if (!current.includes(cell)) {
        if (drag?.cell === cell) endDrag();
        sized.unobserve(cell);
        handle.remove();
        handles.delete(cell);
      }
    }

    current.forEach((cell, index) => {
      let handle = handles.get(cell);
      if (!handle) {
        handle = createHandle(cell);
        handles.set(cell, handle);
        sized.observe(cell);
      }
      // In the order of the columns, which is the order Tab goes. Moved only when it is out of
      // place: moving an element takes focus from it.
      if (layer.children[index] !== handle) {
        layer.insertBefore(handle, layer.children[index] ?? null);
      }

      const bounds = cell.getBoundingClientRect();
      const edge = rightToLeft ? bounds.left : bounds.right;
      handle.style.left = `${edge - origin.left}px`;
      handle.style.height = `${bounds.height}px`;
      handle.toggleAttribute("data-last", index === current.length - 1);
      handle.toggleAttribute("data-rtl", rightToLeft);

      const title =
        (cell.querySelector(".col-title") ?? cell).textContent.trim() ||
        String(index + 1);
      handle.setAttribute("aria-label", label.replace("{0}", () => title));
      handle.setAttribute("aria-valuenow", String(Math.round(bounds.width)));
    });

    // Only when it is needed: a box that scrolls sideways also cuts off, at its bottom, what
    // opens inside a row. A DropdownMenu opens above the page and is safe; a date picker is not.
    const overflows = widths.size > 0 && table.offsetWidth > box.clientWidth;
    box.toggleAttribute("data-overflows", overflows);
  };

  const schedule = () => {
    if (frame) return;
    frame = requestAnimationFrame(() => {
      frame = 0;
      if (widths.size > 0 && headers().some((cell) => !widths.has(cell))) {
        freeze();
      }
      place();
    });
  };

  const endDrag = () => {
    if (!drag) return;
    const { handle, pointerId } = drag;
    drag = null;
    handle.removeAttribute("data-dragging");
    if (handle.hasPointerCapture(pointerId)) {
      handle.releasePointerCapture(pointerId);
    }
  };

  const createHandle = (cell) => {
    const handle = document.createElement("div");
    handle.className = "vibe-grid-resizer";
    handle.tabIndex = 0;
    handle.setAttribute("role", "separator");
    handle.setAttribute("aria-orientation", "vertical");
    handle.setAttribute("aria-valuemin", String(minWidth));
    handle.setAttribute("aria-valuemax", String(maxWidth));

    handle.addEventListener("pointerdown", (event) => {
      if (event.button !== 0 || drag) return;
      // Not the start of a text selection, which also means that focus has to be moved here.
      event.preventDefault();
      handle.focus({ preventScroll: true });
      handle.setPointerCapture(event.pointerId);
      handle.setAttribute("data-dragging", "");
      drag = {
        cell,
        handle,
        pointerId: event.pointerId,
        startX: event.clientX,
        startScroll: box.scrollLeft,
        startWidth: cell.getBoundingClientRect().width,
        before: new Map(widths),
      };
    });

    handle.addEventListener("pointermove", (event) => {
      if (drag?.handle !== handle || drag.pointerId !== event.pointerId) return;
      const moved =
        event.clientX - drag.startX + (box.scrollLeft - drag.startScroll);
      // A press that has not moved is not a new width: it may be half of a double click.
      if (moved === 0 && widths.size === 0) return;
      setWidth(cell, drag.startWidth + (isRightToLeft() ? -moved : moved));
    });

    handle.addEventListener("pointerup", endDrag);
    handle.addEventListener("pointercancel", endDrag);
    handle.addEventListener("lostpointercapture", endDrag);
    handle.addEventListener("dblclick", () => {
      reset();
      place();
    });

    handle.addEventListener("keydown", (event) => {
      if (event.altKey || event.ctrlKey || event.metaKey) return;
      const wider = isRightToLeft() ? "ArrowLeft" : "ArrowRight";
      const narrower = isRightToLeft() ? "ArrowRight" : "ArrowLeft";
      const width = cell.getBoundingClientRect().width;

      if (event.key === wider) {
        setWidth(cell, width + keyboardStep);
      } else if (event.key === narrower) {
        setWidth(cell, width - keyboardStep);
      } else if (event.key === "Home") {
        setWidth(cell, minWidth);
      } else if (event.key === "Enter") {
        reset();
        place();
      } else if (event.key === "Escape" && drag) {
        // Back to the widths there were when the drag began.
        const { before } = drag;
        endDrag();
        reset();
        for (const [key, value] of before) widths.set(key, value);
        if (widths.size > 0) write();
        place();
      } else {
        return;
      }

      // The box scrolls with the same keys, and a dialog around the grid closes with Escape.
      event.preventDefault();
      event.stopPropagation();
    });

    layer.append(handle);
    return handle;
  };

  // Columns come, go and are renamed as Blazor renders, and are measured again as rows arrive.
  const rendered = new MutationObserver(schedule);
  rendered.observe(table.tHead, {
    childList: true,
    subtree: true,
    characterData: true,
  });
  sized.observe(box);
  sized.observe(table);

  place();

  return {
    setLabel(value) {
      label = value;
      place();
    },
    dispose() {
      if (frame) cancelAnimationFrame(frame);
      rendered.disconnect();
      sized.disconnect();
      endDrag();
      reset();
      box.removeAttribute("data-overflows");
      layer.replaceChildren();
      handles.clear();
    },
  };
}
