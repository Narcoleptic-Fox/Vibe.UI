// The version selector on the published docs site. assemble.mjs adds it to every copy's page.
(() => {
  const { root, current, versions } = JSON.parse(
    document.getElementById("docs-versions").textContent,
  );
  const pathParameter = "docs-path";
  const own = versions.find((version) => version.id === current);
  const latest = versions.find((version) => version.kind === "latest");

  // ---------------------------------------------------------------------------
  // Addresses
  // ---------------------------------------------------------------------------

  // Only a version's front page is a file, so a page inside it is passed as a parameter and put
  // back in the address below.
  const addressOf = (version, page) =>
    root + version.path + (page ? `?${pathParameter}=${encodeURIComponent(page)}` : "");

  const pageWithin = (version) =>
    location.pathname.slice((root + version.path).length) + location.search;

  // GitHub Pages answers unknown addresses in every version with the latest release's page.
  const owner =
    versions.find((version) => version.path && location.pathname.startsWith(root + version.path)) ??
    versions.find((version) => !version.path);
  if (owner !== own) {
    location.replace(addressOf(owner, pageWithin(owner)) + location.hash);
    return;
  }

  const requested = new URLSearchParams(location.search).get(pathParameter);
  if (requested !== null) {
    const base = location.origin + root + own.path;
    const address = new URL(base + requested);
    address.hash = location.hash;
    // "../" in the parameter could otherwise lead out of this version.
    history.replaceState(null, "", address.href.startsWith(base) ? address : base);
  }

  // ---------------------------------------------------------------------------
  // Selector and banner
  // ---------------------------------------------------------------------------

  const element = (tag, className, ...children) => {
    const node = document.createElement(tag);
    if (className) node.className = className;
    node.append(...children);
    return node;
  };

  const nameOf = (version) => (version.kind === "next" ? "Next" : version.id);
  const noteOf = { next: "Unreleased", latest: "Latest" };

  // target="_top" keeps Blazor's router from treating another version as one of its own pages.
  const linkTo = (version, ...children) => {
    const link = element("a", "", ...children);
    link.target = "_top";
    link.href = addressOf(version, "");
    return link;
  };

  const createSelector = () => {
    const summary = element("summary", "", element("span", "", "Version"), nameOf(own));
    // The header shows only the name, which says too little on its own to a screen reader.
    summary.setAttribute("aria-label", `Version ${nameOf(own)}`);
    const links = versions.map((version) => {
      const link = linkTo(version, nameOf(version));
      if (noteOf[version.kind]) link.append(" ", element("small", "", noteOf[version.kind]));
      if (version === own) link.setAttribute("aria-current", "true");
      return link;
    });
    const list = element("ul", "", ...links.map((link) => element("li", "", link)));
    const details = element("details", "docs-version", summary, list);

    // Not on "toggle", which comes after the list is already open to a click.
    summary.addEventListener("click", () => {
      // The reader may have moved to another page since the links were made.
      const page = pageWithin(own);
      links.forEach((link, i) => (link.href = addressOf(versions[i], page)));
    });
    details.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && details.open) {
        details.open = false;
        summary.focus();
      }
    });
    details.addEventListener("focusout", (event) => {
      if (event.relatedTarget && !details.contains(event.relatedTarget)) details.open = false;
    });
    document.addEventListener("click", (event) => {
      if (!details.contains(event.target)) details.open = false;
    });
    return details;
  };

  const createBar = () => {
    const bar = element("aside", "docs-version-bar", createSelector());
    bar.setAttribute("aria-label", "Documentation version");
    if (own !== latest) {
      bar.classList.add("docs-version-bar-notice");
      const link = linkTo(latest, `${own.kind === "next" ? "see" : "See"} the latest release, ${latest.id}`);
      if (own.kind === "next") {
        const changes = element("a", "", "See what's new");
        changes.href = `${root}${own.path}whats-new`;
        bar.append(
          element("p", "", "These docs describe changes that aren't released yet. ", changes, " or ", link),
        );
      } else {
        bar.append(element("p", "", `These docs describe version ${own.id}. `, link));
      }
    }
    return bar;
  };

  document.addEventListener("DOMContentLoaded", () => {
    // Above the app, where Blazor doesn't render. A narrow header has no room for the selector,
    // so the bar holds a second one for narrow screens.
    document.body.prepend(createBar());

    // The header is Blazor's, so the selector goes in once it exists, and again if it is replaced.
    const selector = createSelector();
    const attach = () => {
      if (!selector.isConnected) {
        document.querySelector("header .docs-brand-name")?.closest("a").after(selector);
      }
    };
    attach();
    new MutationObserver(attach).observe(document.getElementById("app"), {
      childList: true,
      subtree: true,
    });
  });
})();
