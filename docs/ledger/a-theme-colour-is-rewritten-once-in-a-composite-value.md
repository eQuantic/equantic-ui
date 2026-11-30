- **2026-11-30 · A theme colour is rewritten once in a composite value**: the web's theme colour map, on the server and
  in the runtime, reads a border, a shadow or a gradient once, start to end, so a colour's fallback is its own Standard
  pair and never another role's variable written inside it. A theme whose plain role shares the Standard pair of a role
  with a More pair wrote `var(--eq-color-border-strong, var(--eq-color-border, …))` inside a border; the atomizer's
  shared fixture now pins that theme's composites on both sides
  ([#2009](https://github.com/eQuantic/equantic-ui/issues/2009), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
