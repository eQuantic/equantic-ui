# Proposal

Closes #2673, a sub-issue of feature #2498.

## Why

A person who turns Reduce Motion on still sees every transition run in a browser. Photon draws the new value at once, for every channel, so the same screen answers the same setting in two ways.

Measured on the dashboard with Playwright, reading the computed `transition` of every element: 82 elements on the home page have one with the setting off and 82 with it on, two of them on `translate` and two on `flex-grow`. `/layout` has 34 and `/clock` 33, the same in both.

The sheet names what it stills one by one (a presence, the spinner's stagger, the caret, a loop), and a `TransitionSpec` crosses as an atomic class with its duration written in it.

## What Changes

- **With Reduce Motion on, a transition the SDK writes takes no time in a browser**, its delay included, so the new value is drawn at once, colour included, as on Photon. It covers a style's `Transition`, a weight that animates, an anchored panel and its scrim, a draggable's way back to its rest, a pressable's background, a panel revealed by hover, and a sheet let go before it is dismissed.
- **It follows the setting on the page that is open**, both ways, with no render.
- **A `transition` that a page writes itself through `HtmlElement` stays as it was written.** It is the page's own CSS.
- An app writes nothing for it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion`: a style's transition honours Reduce Motion on every target.

## Impact

- **Public surface:** none. **Developer surface:** none.
- **The web realizer and the runtime** write each time as `calc(200ms * var(--eq-motion, 1))`, through one function on each side (`TokenCss.MotionTime`, `motionTime`). The token sheet declares the variable and brings it to 0 under `prefers-reduced-motion`.
- **eqc, Photon, the SDKs and the templates** do not change.
- **Rules of `docs/PRINCIPLES.md` followed:** one screen answers the same on every target, and the SDK resolves the platform's detail itself.
