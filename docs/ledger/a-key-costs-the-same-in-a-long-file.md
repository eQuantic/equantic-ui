- **2026-12-27 · A key in the code editor costs the same in a long file**: a Bug under #2901
  ([#3115](https://github.com/eQuantic/equantic-ui/issues/3115)), found by the benchmark beside Monaco and CodeMirror 6
  (#3081). Every key carried every region that folds through every edit, handed the block every one of them and copied
  the document's lines one at a time, all of it once per caret. An edit that moves no line now carries no region, the
  block is handed the regions of the lines it draws and the folded ones, and the lines are copied whole.
