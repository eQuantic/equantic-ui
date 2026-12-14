/**
 * Copies the Marketplace icon in from the repository's own assets, and refuses one that would be
 * rejected.
 *
 * `vsce` only packages what is inside the extension folder, so the icon has to be copied rather than
 * referenced — and a copy is a thing that drifts. This ran once by hand and the copy was a stale
 * 100x100 within the same minute the source became 128x128, which is the whole argument for doing it
 * on every package.
 *
 * The Marketplace requires PNG, at least 128x128, and prohibits SVG. That rule is checked HERE, where
 * it can still stop the build, rather than by an upload that fails after a tag has been pushed.
 */
import { spawnSync } from 'node:child_process';
import { copyFileSync, cpSync, existsSync, mkdirSync, readFileSync, rmSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const extension = resolve(here, '..');
const source = resolve(extension, '../../assets/equantic-vscode-icon.png');
const target = join(extension, 'icon.png');

if (!existsSync(source)) {
  console.error(`prepare-assets: ${source} is not there.`);
  process.exit(1);
}

const bytes = readFileSync(source);

// The signature, then IHDR's width and height — which is all a PNG has to say for this.
if (!bytes.subarray(0, 8).equals(Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]))) {
  console.error('prepare-assets: the icon is not a PNG. The Marketplace prohibits SVG and accepts PNG.');
  process.exit(1);
}

const width = bytes.readUInt32BE(16);
const height = bytes.readUInt32BE(20);

if (width < 128 || height < 128) {
  console.error(`prepare-assets: the icon is ${width}x${height}; the Marketplace requires at least 128x128.`);
  console.error('Re-export it rather than upscaling — a listing icon is permanent-ish and soft edges show.');
  process.exit(1);
}

copyFileSync(source, target);

// The browser runtime, bundled as a FALLBACK. A web project carries its own in wwwroot/_equantic —
// that one always wins, because it matches the project's SDK version exactly. A NATIVE project has no
// wwwroot at all: its components are the same write-once C#, but nothing in its build produces the
// web runtime the preview mounts them with. Without this copy, a native project's preview dies on
// "runtime.js is missing" — an instruction no amount of building can satisfy.
//
// That bundle is a BUILD OUTPUT of the Server project and is never committed (#273), so it is built
// here, from the tree being packaged, by the same target that builds it for the Server — never copied
// from whatever a previous build happened to leave behind.
const server = resolve(extension, '../../src/eQuantic.UI.Server/eQuantic.UI.Server.csproj');
// The runtime's SET: the core, the dev runtime and the modules the page imports by name, in one folder (#2196).
const runtimeSource = resolve(extension, '../../src/eQuantic.UI.Server/wwwroot/runtime');
const runtimeDir = join(extension, 'runtime');
const bundled = spawnSync('dotnet', ['msbuild', '-restore', server, '-t:BundleRuntime', '-nologo', '-v:quiet'], { stdio: 'inherit' });
if (bundled.error || bundled.status !== 0 || !existsSync(join(runtimeSource, 'runtime.js'))) {
  console.error(`prepare-assets: bundling the runtime through ${server} failed — ${bundled.error?.message ?? `exit ${bundled.status}`}.`);
  process.exit(1);
}
// The whole set, not one file: a module of it imports its chunks by a path beside it. The maps and the bundler's
// metafile stay out, as they stay out of the Server's package.
rmSync(runtimeDir, { recursive: true, force: true });
mkdirSync(runtimeDir, { recursive: true });
cpSync(runtimeSource, runtimeDir, {
  recursive: true,
  filter: (file) => !file.endsWith('.map') && !file.endsWith('runtime.meta.json'),
});

console.log(`prepare-assets: icon ok (${width}x${height}, ${bytes.length} bytes); runtime bundled`);
