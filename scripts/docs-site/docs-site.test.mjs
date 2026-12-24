import assert from "node:assert/strict";
import { mkdir, mkdtemp, readFile, readdir, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { assemble, preparePage } from "./assemble.mjs";
import { planVersions } from "./versions.mjs";

const summary = (tags) => planVersions(tags, "sha").map(({ id, path, kind }) => [id, path, kind]);
const page = '<html><head><base href="/" /></head><body></body></html>';

test("main has the site's address until a release is tagged, and alphas don't count", () => {
  assert.deepEqual(summary(["1.0.0-Alpha", "1.0.0-Alpha1", "nightly", "v1.0.0-alpha.2"]), [
    ["next", "", "next"],
  ]);
});

test("the newest pre-release is the latest while nothing is stable", () => {
  assert.deepEqual(summary(["v1.0.0-beta", "1.0.0-beta.2", "1.0.0-rc.1", "1.0.0-beta.10"]), [
    ["next", "next/", "next"],
    ["1.0.0-rc.1", "", "latest"],
    ["1.0.0-beta.10", "1.0.0-beta.10/", "other"],
    ["1.0.0-beta.2", "1.0.0-beta.2/", "other"],
    ["1.0.0-beta", "1.0.0-beta/", "other"],
  ]);
});

test("a stable release stays the latest when the next beta comes out", () => {
  assert.deepEqual(summary(["1.0.0", "1.0.0-rc.1", "1.1.0-beta"]), [
    ["next", "next/", "next"],
    ["1.1.0-beta", "1.1.0-beta/", "other"],
    ["1.0.0", "", "latest"],
    ["1.0.0-rc.1", "1.0.0-rc.1/", "other"],
  ]);
});

test("a version tagged both with and without a v is published once, from its own tag name", () => {
  const plan = planVersions(["v1.0.0", "1.0.0"], "sha");
  assert.equal(plan.length, 2);
  assert.equal(plan[1].ref, "refs/tags/v1.0.0");
  assert.equal(plan[0].ref, "sha");
});

test("a page that can't be pointed at its address stops the deployment", () => {
  const versions = planVersions(["1.0.0"], "sha");
  assert.throws(() => preparePage("<head></head>", versions[0], versions, "/x/"), /exactly one/);
});

test("the copies are put together as one site", async () => {
  const directory = await mkdtemp(join(tmpdir(), "docs-site-"));
  const versions = planVersions(["1.0.0", "1.0.0-beta"], "sha");
  for (const { id } of versions) {
    const build = join(directory, "builds", `docs-${id}`);
    await mkdir(build, { recursive: true });
    await writeFile(join(build, "index.html"), page);
    await writeFile(join(build, "app.wasm"), id);
    await writeFile(join(build, "app.wasm.br"), id);
  }

  const output = join(directory, "site");
  await assemble(join(directory, "builds"), output, "/docs/", versions);
  const read = (file) => readFile(join(output, file), "utf8");

  assert.deepEqual((await readdir(output)).sort(), [
    ".nojekyll", "1.0.0-beta", "404.html", "app.wasm", "docs-versions.css", "docs-versions.js",
    "index.html", "next",
  ]);
  assert.equal(await read("app.wasm"), "1.0.0");
  assert.equal(await read("next/app.wasm"), "next");
  assert.match(await read("index.html"), /<base href="\/docs\/" \/>/);
  assert.match(await read("next/index.html"), /<base href="\/docs\/next\/" \/>/);
  assert.match(await read("1.0.0-beta/index.html"), /"current":"1.0.0-beta"/);
  assert.equal(await read("404.html"), await read("index.html"));
  assert.doesNotMatch(await read("index.html"), /noindex/);
  assert.match(await read("next/index.html"), /noindex/);
});

test("a site with one version has no selector", () => {
  const versions = planVersions([], "sha");
  assert.doesNotMatch(preparePage(page, versions[0], versions, "/docs/"), /docs-versions/);
});
