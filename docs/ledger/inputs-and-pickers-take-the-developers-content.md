- **2026-11-30 · Inputs and pickers take the developer's own content**: a field's title, helper and error are nodes
  of the app's own, drawn in the look the field states for each, and the title names the entry while the helper or
  the error describes it through #1916's parts, so a title that is a component of the app's own names the field by
  the words it draws, on the web and on Photon. A field named in a cell of its own takes `semanticLabel`, a string
  never drawn, and a hidden title with none is refused. A select's hint and an upload area's title and hint are
  nodes, and `MoneyInput` and `NumberInput` take a style. The naming parts' claim is narrower on the three
  producers: a control that names itself is claimed against the parts that name, and the description beside it
  still describes it. A picker's drawn title does not name it yet
  ([#2061](https://github.com/eQuantic/equantic-ui/issues/2061))
  ([#1609](https://github.com/eQuantic/equantic-ui/issues/1609), under
  [#1548](https://github.com/eQuantic/equantic-ui/issues/1548)).
