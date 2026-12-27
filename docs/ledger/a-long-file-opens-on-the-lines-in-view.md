- **2026-12-24 · A long file opens on the lines a view can show**
  ([#2808](https://github.com/eQuantic/equantic-ui/issues/2808)): a `CodeEditor` and a `CodeDiff` built every line of the
  file on their first frame, before layout had said how tall the view was, and in the page a server writes: 20,000 lines
  and 738 MB for a window that shows 51. They take the view for as tall as it can turn out to be now, the height they
  state or 4,320 dp, so what the first frame builds does not grow with the file and a tall window has no blank line.
  A view put on the page again, or moved within it, draws the lines it shows: a scroll view on the web says where it stands
  as it comes on screen, as Photon's always has.
  Proposed and archived through OpenSpec (`openspec/specs/code-editor`, `openspec/specs/code-diff`).
