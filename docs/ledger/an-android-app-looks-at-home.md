- **2026-12-29 · An Android app's icon fills its shape, and the clock is read over a light app**
  ([#3344](https://github.com/eQuantic/equantic-ui/issues/3344),
  [#881](https://github.com/eQuantic/equantic-ui/issues/881)): the SDK wrote the plain icon of before Android 8, which a
  launcher puts, smaller, in a circle of its own. It writes an adaptive one now, from the same `Assets/AppIcon`: the
  artwork is what the launcher cuts its shape from, whole, and goes on around it in the colour its edge ends in. The shell
  also never said how to draw what the system's bars hold, which Android does not work out by itself, so over a light app
  the clock was white on white. It follows the mode the host draws in, and so does the window's
  ground, which Android lays under the navigation's buttons and draws them by. Proposed and archived through OpenSpec
  (`openspec/specs/app-icon`, `openspec/specs/phone-window`).
