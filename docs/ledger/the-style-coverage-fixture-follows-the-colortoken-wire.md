- **2026-12-20 · The style coverage fixture follows how a ColorToken crosses**: `main` went red when #2562 and #2564 met:
  #2562 pinned the twin's probes while every `ColorToken` still crossed with its More legs and `differsAtMore`, and
  #2564 makes `EqJson` write them only for a token that steps up at more contrast. The fixture is regenerated, and its
  diff is exactly those legs of tokens that do not step up
  ([#2580](https://github.com/eQuantic/equantic-ui/issues/2580)).
