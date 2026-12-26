- **2026-12-24 · Tab stops where each browser's own Tab does, in Firefox as in Chromium**: the walk of the one focus
  manager must stop where the browser's own would, and its rule for a box that scrolls was Chromium's alone, measured
  with two cases missing. Firefox stops at every box that scrolls, whatever it holds, so on 21 of the dashboard's
  screens the walk went past the page's content, which the keyboard then could not scroll. Chromium stops at one whose
  controls Tab passes by, and at the inner of two. Each engine now has its own rule, told by a member of the window
  only Firefox has. A frame behind a control the walk skips was focused by a script, and both browsers go on in a frame
  focused that way from where a press left it, past its first controls: the browser's own Tab enters it now, with what
  stands on the way held out of that one key, and with it a box that would become a stop for want of the only control
  it held. The focus cases of the browser suite run in Firefox too, every screen among them. Proposed and archived
  through OpenSpec (`openspec/specs/focus-traversal`), [#2823](https://github.com/eQuantic/equantic-ui/issues/2823).
