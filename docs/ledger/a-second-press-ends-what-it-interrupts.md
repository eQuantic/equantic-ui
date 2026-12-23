- **2026-12-22 · A second press ends what the first had begun, and a program just written starts.** On Photon, a press that
  went down while another was still held forgot a carried item of a list or of a drop zone and a dragged surface instead
  of ending them: the item stayed dimmed with its copy over the frame, and the surface stayed where the pointer had it.
  On a canvas the second press did not even forget them, and its moves went on dragging. `PhotonHost.EndArmedPress` is
  now the one end of what a press armed, for a new press and for a shell's cancel alike, so a selection dragged in a
  field, in code or in a sheet stops there too, and a control the first press held is drawn at rest. A pan that takes the
  press does the same: a row pulled down at the top of its list no longer stays drawn pressed, and a field in a table's
  cell no longer goes on selecting. On Linux, `RunProgram` met "Text file busy" on a program the build had
  just written, and failed the step with MSB6003: it starts the program again, for ten seconds at most, as the tests'
  own helper has since #1206 ([#2504](https://github.com/eQuantic/equantic-ui/issues/2504),
  [#2680](https://github.com/eQuantic/equantic-ui/issues/2680),
  [#2752](https://github.com/eQuantic/equantic-ui/issues/2752)).
