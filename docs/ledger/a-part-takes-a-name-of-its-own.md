- **2026-12-05 · A part takes a name of its own, as Flutter's Semantics(label:)**: a Task under #1545
  ([#1935](https://github.com/eQuantic/equantic-ui/issues/1935)). A composite with no words of its own, a glyph and a
  decoration a builder draws for a breadcrumb's current crumb, could be merged or excluded and never named. `Semantics`
  names it: one stop, a picture named by its `Label`, with nothing it draws heard besides, on a `role="img"` host on the
  web, since an `aria-label` on a generic element is read by no one, and as an image stop on Photon. An empty label
  names nothing. Proving it inside a merge found that the web's merge reading walked into every element holding
  something hidden, so a part named by its author over a decorative glyph lost its name there; an element named by its
  author is now one part whatever it hides, in the realizer and the browser's twin. A control named by its content that
  holds a labelled graphic is read differently by the browser than by Photon and the harness, an older gap filed as
  [#2096](https://github.com/eQuantic/equantic-ui/issues/2096).
