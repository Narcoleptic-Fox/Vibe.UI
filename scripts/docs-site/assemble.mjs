// Puts the separately built copies of the docs site together as one site.
//
//   DOCS_VERSIONS='<json from versions.mjs>' node assemble.mjs <builds> <output> <base path>
//
// <builds> holds one published wwwroot per version, in docs-<id>. The version selector is added
// here, not in the docs app, so a copy built from an old tag gets the current selector too.

import { cp, mkdir, readFile, readdir, rm, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));

/** Points a copy's index.html at its own address and adds the selector to it. */
export function preparePage(html, current, versions, basePath) {
  const base = '<base href="/" />';
  if (html.split(base).length !== 2 || html.split("</head>").length !== 2) {
    throw new Error(`${current.id}: index.html must have exactly one ${base} and one </head>.`);
  }

  html = html.replace(base, `<base href="${basePath}${current.path}" />`);
  // One version means there is nothing to choose yet.
  if (versions.length < 2) return html;

  const data = {
    root: basePath,
    current: current.id,
    versions: versions.map(({ id, path, kind }) => ({ id, path, kind })),
  };
  // Only the latest release should turn up in search results.
  const robots = current.kind === "latest" ? "" : '    <meta name="robots" content="noindex" />\n';
  // The script is not deferred: it corrects the address before Blazor reads it.
  return html.replace(
    "</head>",
    `${robots}    <link rel="stylesheet" href="${basePath}docs-versions.css" />
    <script type="application/json" id="docs-versions">${JSON.stringify(data)}</script>
    <script src="${basePath}docs-versions.js"></script>
</head>`,
  );
}

export async function assemble(builds, output, basePath, versions) {
  await rm(output, { recursive: true, force: true });
  await mkdir(output, { recursive: true });

  for (const version of versions) {
    const target = join(output, version.path);
    // GitHub Pages compresses files itself and never serves the .br and .gz copies.
    await cp(join(builds, `docs-${version.id}`), target, {
      recursive: true,
      filter: (source) => !/\.(br|gz)$/.test(source),
    });
    const page = join(target, "index.html");
    await writeFile(page, preparePage(await readFile(page, "utf8"), version, versions, basePath));
  }

  // GitHub Pages answers every address that isn't a file with the root 404.html, for all versions.
  // The selector's script sends the ones that belong to another version there.
  await cp(join(output, "index.html"), join(output, "404.html"));
  await writeFile(join(output, ".nojekyll"), "");
  for (const file of (await readdir(here)).filter((name) => /^docs-versions\.(js|css)$/.test(name))) {
    await cp(join(here, file), join(output, file));
  }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [builds, output, basePath] = process.argv.slice(2);
  if (!basePath?.startsWith("/") || !basePath.endsWith("/")) {
    throw new Error("Usage: assemble.mjs <builds> <output> </base/path/>");
  }
  await assemble(builds, output, basePath, JSON.parse(process.env.DOCS_VERSIONS));
}
