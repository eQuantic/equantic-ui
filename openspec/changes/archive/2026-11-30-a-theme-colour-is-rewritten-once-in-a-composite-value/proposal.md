# Proposal

Closes #2009, a Bug under #1587.

## Why

On the web every atomic class reads a theme colour through the theme's variable, with the colour's Standard pair as the fallback, so a page steps up to the More palette without a class of its own. `ThemeVarMap.Rewrite`, and its twin `rewrite` in the runtime's atomizer, wrote those variables into a composite value (a border, a shadow, a gradient) one entry at a time, each on the value the entries before it had already rewritten. A later entry could therefore match inside the fallback an earlier one had just written, and the value came out nested:

```css
border: 1px solid var(--eq-color-border-strong, var(--eq-color-border, light-dark(#c9ced6, #4c5664)));
```

That happens when one role's written colour holds another role's whole value: since #1951, a role with no More pair whose value is the Standard pair of a role with one, or a mode-equal hex inside a `light-dark()`. The shipped palette holds neither; a theme an app writes can. The CSS paints the right colour, but the fallback no longer says only the role's own pair, and the class text depends on the order the roles were registered.

## What Changes

- **A composite value is read once, start to end.** At each position the colours written with a More pair are tried before the plain ones, as before, and a replacement is passed over whole, so no entry is ever looked for inside a fallback the map just wrote. A value that is a token's whole value is still its variable before anything is looked for inside it, and a match still counts only where the next character cannot extend a hex literal.
- **A value that holds no token passes through as it is**, before it is read position by position.
- **Both atomizers write the same text**, and the atomizer's shared fixture pins it under a theme whose roles share a pair (`"theme":"shared-pair"`), which both suites replay.

## Impact

- `eQuantic.UI.Web`: `ThemeVarMap`.
- `eQuantic.UI.Runtime`: the atomizer's `rewrite`.
- `openspec/specs/design-system`.
- No page of the wiki describes how a composite value is rewritten, so none changes.
