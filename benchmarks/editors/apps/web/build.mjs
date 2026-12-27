// Bundles the pages with esbuild, minified, with a hash in every name, and writes what the server needs to know of each:
// its first script, the scripts that one imports at once, its stylesheet and its worker. Each page is a build of its own,
// so none carries what only another uses.
import { build } from 'esbuild';
import { readFileSync, rmSync, writeFileSync } from 'node:fs';
import { basename, join } from 'node:path';

const out = 'wwwroot/assets';
rmSync(out, { recursive: true, force: true });
const common = { bundle: true, minify: true, target: 'es2022', outdir: out, metafile: true, legalComments: 'none', entryNames: '[name]-[hash]' };
const url = (file) => (file ? `/assets/${basename(file)}` : null);
const versionOf = (name) => JSON.parse(readFileSync(join('node_modules', name, 'package.json'), 'utf8')).version;

const page = async (name, entry, version, worker) => {
  const { metafile } = await build({
    ...common,
    format: 'esm',
    entryPoints: { [name]: entry },
    splitting: true,
    chunkNames: `${name}-chunk-[hash]`,
    assetNames: '[name]-[hash]',
    loader: { '.ttf': 'file' },
  });
  const [script, output] = Object.entries(metafile.outputs).find(([, each]) => each.entryPoint === entry);
  const imports = new Set();
  const walk = (file) => {
    for (const next of metafile.outputs[file].imports) {
      if (next.kind !== 'import-statement' || imports.has(next.path)) continue;
      imports.add(next.path);
      walk(next.path);
    }
  };
  walk(script);
  return { script: url(script), imports: [...imports].map(url), style: url(output.cssBundle), worker, version };
};

const { metafile } = await build({
  ...common,
  format: 'iife',
  entryPoints: { 'monaco-worker': 'node_modules/monaco-editor/esm/vs/editor/editor.worker.js' },
});
const worker = url(Object.keys(metafile.outputs)[0]);
const monaco = versionOf('monaco-editor');
const codemirror = versionOf('@codemirror/view');
writeFileSync('pages.json', JSON.stringify({
  'monaco': await page('monaco', 'monaco/main.js', monaco, worker),
  'monaco-defaults': await page('monaco-defaults', 'monaco/defaults.js', monaco, worker),
  'codemirror': await page('codemirror', 'codemirror/main.js', codemirror, null),
}, null, 2) + '\n');
