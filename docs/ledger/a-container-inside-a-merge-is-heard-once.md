- **2026-12-24 · A container inside a merge is heard once, and what a part names keeps its name there**: the issue was
  that the browser took a group a `LabelPart` names for an inner merge and removed its role, where the server kept it.
  Reading both targets beside each other said the server was wrong too. A merge hides the words it reads, so what a part
  names by them had no name left: a set of radios, and a dialog whose title is a `MergeSemantics`, were heard as nothing in
  Chromium and in Firefox. A `Group`, a `LiveRegion` or a set of radios inside a merge was heard again after it, empty, and
  the label its author gave it was in no name. Photon, which had the container right, read a merge without the frame's
  parts, so a second checkbox named by the words beside it was a checkbox with no name. Now a nameable lists the words a
  merge hid, a container that holds no control is hidden with them, one that holds a control keeps its role, and one test
  reads the twenty-four combinations on both targets. The review then read twenty-six thousand random screens on both, and
  found words said twice, a description and a text's link among them, and a dialog whose words went into the name of the
  merge it was written in. Each word is said once now, where it stands, [#2856](https://github.com/eQuantic/equantic-ui/issues/2856) and
  [#2905](https://github.com/eQuantic/equantic-ui/issues/2905).
