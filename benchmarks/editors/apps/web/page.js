// What Monaco's page and CodeMirror's share: the file the server wrote into the page, and the buttons of
// benchmarks/editors/CONTRACT.md. Each page hands in what its own editor does for each of them.

/** The file to open. */
export const text = JSON.parse(document.getElementById('document').textContent);

/** The type the three draw in: the size and the line eQuantic.UI's editor has in a page with a mouse, and no page sets. */
export const type = { family: 'ui-monospace, SFMono-Regular, Menlo, Consolas, "Liberation Mono", monospace', size: 11.5, line: 17 };

const hashOf = (lines) => {
  let hash = 2166136261;
  let length = 0;
  let first = true;
  for (const line of lines) {
    if (!first) {
      hash = Math.imul(hash ^ 10, 16777619);
      length++;
    }
    first = false;
    for (let at = 0; at < line.length; at++) hash = Math.imul(hash ^ line.charCodeAt(at), 16777619);
    length += line.length;
  }
  return { hash: (hash >>> 0).toString(16).padStart(8, '0'), length };
};

/**
 * Wires the page's buttons to an editor.
 * @param {{ middle(): void, end(): void, carets(): void, replace(): void, undo(): void, close(): void,
 *   lines(): string[], caret(): [number, number], count(): number }} editor
 */
export function wire(editor) {
  for (const name of ['middle', 'end', 'carets', 'replace', 'undo', 'close']) {
    document.getElementById(name).addEventListener('click', () => editor[name]());
  }
  document.getElementById('read').addEventListener('click', () => {
    const lines = editor.lines();
    const { hash, length } = hashOf(lines);
    const [line, column] = editor.caret();
    document.getElementById('state').textContent =
      `lines=${lines.length} length=${length} hash=${hash} caret=${line}:${column} carets=${editor.count()}`;
  });
}
