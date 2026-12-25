/**
 * The webview's script is a STRING inside the extension, so `tsc` checks the string and not the
 * JavaScript in it. A stray backtick, an unescaped `${`, a typo in a handler — all compile cleanly
 * and fail only when the panel is opened, as a blank frame.
 *
 * This extracts the document the panel builds and parses the script out of it, which is the one
 * check that would have caught it. Runs after every compile.
 */
import { readFileSync } from 'node:fs';

const source = readFileSync(new URL('../out/preview.js', import.meta.url), 'utf8');

const marker = source.indexOf('/* html */ `');
if (marker < 0) {
  console.error('verify-webview: no HTML template found in out/preview.js — has the panel changed shape?');
  process.exit(1);
}

// Walk to the backtick that closes the template, stepping over escapes and ${…} interpolations.
const open = source.indexOf('`', marker);
let end = open + 1;
let depth = 0;
for (; end < source.length; end++) {
  if (source[end] === '\\') { end++; continue; }
  if (source[end] === '`' && depth === 0) break;
  if (source[end] === '$' && source[end + 1] === '{') { depth++; end++; continue; }
  if (source[end] === '}' && depth > 0) depth--;
}

const template = source.slice(open + 1, end);
const html = new Function('nonce', 'csp', `return \`${template}\``)('NONCE', 'CSP');

const script = html.match(/<script nonce="NONCE">([\s\S]*?)<\/script>/);
if (!script) {
  console.error('verify-webview: the nonced script block is missing from the document.');
  process.exit(1);
}

try {
  // eslint-disable-next-line no-new-func
  new Function(script[1]);
} catch (error) {
  console.error(`verify-webview: the webview script does not parse — ${error.message}`);
  console.error('This would open as a blank preview with nothing to explain it.');
  process.exit(1);
}

/**
 * Parsing is not enough. A template literal EATS escapes — `\n` becomes a newline and `\d` becomes
 * a plain `d` — so a regex written into the panel can arrive semantically different while still
 * parsing perfectly. `/^-?\d+$/` silently becoming `/^-?d+$/` matches nothing and nobody notices.
 * These are the literals whose meaning depends on a backslash surviving.
 */
const survives = [
  [String.raw`/^-?\d+(\.\d+)?[fFdDmM]?$/`, 'the number-literal test'],
  [String.raw`/"@equantic\/runtime"/g`, 'the runtime specifier the compiled module is pointed at'],
  [String.raw`'\n\n'`, 'the blank line in a reported error'],
  // Written as the CHARACTER in the source rather than as `\u2192`, precisely so there is no
  // backslash to lose — and checked here so it stays that way.
  [String.raw`→`, 'the arrow the drag badge reads "Text → 3 of 5" with'],
  [String.raw`∅`, 'the empty-set mark on a container that takes no insertion'],
];

const eaten = survives.filter(([needle]) => !script[1].includes(needle));
if (eaten.length > 0) {
  for (const [needle, what] of eaten) {
    console.error(`verify-webview: ${what} did not survive the template — expected ${needle} in the emitted script.`);
  }
  console.error('A template literal consumes escapes; double the backslash, or write the character itself.');
  process.exit(1);
}

/**
 * A string literal reaches the panel as the file writes it, and the text box reads it with JSON.parse. C# has escapes
 * that JSON does not (`\'`, `\0`, `\x41`, `\U0001F600`), and takes a tab as it is typed, so a literal the box accepts
 * and JSON refuses throws while the panel is being drawn, and leaves it without one property. Such a literal is edited
 * as the C# it is.
 */
const simple = script[1].match(/const SIMPLE_STRING = (\/.*\/);/);
if (!simple) {
  console.error('verify-webview: SIMPLE_STRING is gone from the script; what decides which string is a text box?');
  process.exit(1);
}
const isSimple = new Function(`return ${simple[1]}`)();
const literals = [
  [String.raw`"Save"`, 'Save'],
  [String.raw`""`, ''],
  [String.raw`"a \"b\" \\ c"`, 'a "b" \\ c'],
  [String.raw`"one\ntwo\tthree"`, 'one\ntwo\tthree'],
  [String.raw`"caf\u00e9"`, 'caf\u00e9'],
  [String.raw`"It\'s done"`, null],
  [String.raw`"\U0001F600 Hi"`, null],
  [String.raw`"\x41"`, null],
  [String.raw`"\0"`, null],
  [String.raw`"\e[0m"`, null],
  ['"a\ttab as typed"', null],
  [String.raw`$"Add {1}"`, null],
  [String.raw`@"C:\temp"`, null],
  [String.raw`"Add" + " one"`, null],
];
const misread = literals.filter(([literal, text]) => {
  if (!isSimple.test(literal)) return text !== null;
  try { return JSON.parse(literal) !== text; } catch { return true; }
});
if (misread.length > 0) {
  for (const [literal, text] of misread) {
    console.error(`verify-webview: ${literal} should be ${text === null ? 'edited as C#' : 'a text box'}, and is not.`);
  }
  process.exit(1);
}

/**
 * Every element the script reaches for has to exist in the document it reaches into.
 *
 * `getElementById` answers null for a name that is not there — silently, at load — and the failure
 * surfaces only when a pointer first touches that feature, as a TypeError in a webview nobody has
 * the console open for. The panel opens and looks perfectly well until then.
 */
const wanted = [...script[1].matchAll(/getElementById\('([^']+)'\)/g)].map((match) => match[1]);
const absent = [...new Set(wanted)].filter((id) => !html.includes(`id="${id}"`));
if (absent.length > 0) {
  console.error(`verify-webview: the script asks for #${absent.join(', #')}, which the document does not contain.`);
  console.error('getElementById would answer null and the feature would throw on first use.');
  process.exit(1);
}

console.log(
  `verify-webview: ok (${script[1].length} chars of script, ${html.length} of document, `
  + `${new Set(wanted).size} elements resolved)`);
