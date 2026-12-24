// Decides which copies of the docs site get published: "next" from main, and one per release tag.
//
//   git ls-remote --tags --refs origin | node versions.mjs <main commit>
//
// prints the list as JSON, for the build matrix and for assemble.mjs.

import { fileURLToPath } from "node:url";

// 1.0.0, 1.0.0-beta, 1.0.0-beta.2, 1.0.0-rc.1, each with or without a leading "v".
// The alphas are left out on purpose: they are deprecated.
const releaseTag = /^v?((\d+)\.(\d+)\.(\d+)(?:-(beta|rc)(?:\.(\d+))?)?)$/;

function parse(tag) {
  const match = releaseTag.exec(tag);
  if (!match) return null;
  const [, id, major, minor, patch, stage, number] = match;
  const rank = stage === undefined ? 2 : stage === "rc" ? 1 : 0;
  return {
    id,
    ref: `refs/tags/${tag}`,
    stable: stage === undefined,
    // "beta" sorts before "beta.0", as in semantic versioning.
    order: [major, minor, patch, rank, number ?? -1].map(Number),
  };
}

function newestFirst(a, b) {
  const index = a.order.findIndex((part, i) => part !== b.order[i]);
  return index < 0 ? 0 : b.order[index] - a.order[index];
}

/**
 * The copies to publish, in menu order. `path` is where each one lives below the site's address.
 *
 * The latest release has the site's own address. That is the newest stable release, or the newest
 * pre-release while there is no stable one, so a 1.1 beta doesn't replace the 1.0 docs. Until the
 * first release is tagged, main has that address, as it did before there were versions.
 */
export function planVersions(tags, mainRef) {
  const releases = tags
    .map(parse)
    .filter(Boolean)
    .sort(newestFirst)
    .filter((release, i, all) => release.id !== all[i - 1]?.id);
  const latest = releases.find((release) => release.stable) ?? releases[0];

  return [
    { id: "next", ref: mainRef, path: latest ? "next/" : "", kind: "next" },
    ...releases.map(({ id, ref }) => ({
      id,
      ref,
      path: id === latest.id ? "" : `${id}/`,
      kind: id === latest.id ? "latest" : "other",
    })),
  ];
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const mainRef = process.argv[2];
  if (!mainRef) throw new Error("Usage: versions.mjs <main commit>, with `git ls-remote --tags --refs` on stdin");
  let input = "";
  for await (const chunk of process.stdin) input += chunk;
  const tags = [...input.matchAll(/\trefs\/tags\/(\S+)/g)].map((match) => match[1]);
  console.log(JSON.stringify(planVersions(tags, mainRef)));
}
