# Proposal

Closes #1951, a Bug under #1587.

## Why

An app's own `ColorToken` can state a More pair (`WithMore`). Photon resolves every token at the host's contrast level, so those colours showed when a person asked for more contrast. The web wrote an app token with its Standard pair only (`TokenCss.Value`), and only the theme's own colour variables stepped up, under `@media (prefers-contrast: more)`. That block, and the tile toggles it flips (#1937), was written only when a theme token differed at More. So a text, a border or a tile tinted by an app token drew its More colours on Photon and its Standard ones on the web. A colour derived from a theme token that has a More pair (a hover mix, a token at an opacity) met the same, since it is no theme variable.

## What Changes

- **A token with a More pair is written with both pairs**, each behind the contrast toggle that selects it: `var(--eq-on-more, standard) var(--eq-on-std, more)`, on the server (`TokenCss.Value`) and in the runtime's twin (`tokenValue`).
- **The theme's stylesheet flips the toggles under `prefers-contrast: more` whatever the theme states.** A theme without a More palette writes the toggles alone under the query, and its colour variables stay where they are.
- **A theme colour is still read through its variable**, with its Standard pair as the fallback: the atomizer keys a theme colour by the value the realizer writes, More pair included, so the class a theme colour writes does not change. Two theme roles share a variable only when both their pairs agree.
- **The canvas's SVG painter keeps the Standard pair.** It writes presentation attributes, which take no `var()`.

## Impact

- `eQuantic.UI.Web`: `TokenCss.Value`, `ThemeStylesheet`, `ThemeVarMap`, `SvgCanvasPainter`.
- `eQuantic.UI.Runtime`: `tokenValue`, the atomizer's twin and the canvas painter's twin; the served runtime grows.
- `openspec/specs/design-system`.
- The wiki's Design System page, in five languages.
