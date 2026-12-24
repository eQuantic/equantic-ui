- **2026-12-22 · A pictured focus rings the control a real one lands on**: a Bug under #2498
  ([#2493](https://github.com/eQuantic/equantic-ui/issues/2493)). A pressable that holds one button lends itself to it
  since #2319 and is no stop of the keyboard's, while `Simulated(SimulatedState.Focused, …)` still marked the wrapper,
  so a gallery drew the ring of a menu's trigger around the wrapper's box. Both web lowerings mark the button now, and a
  pressable that holds a control among other things keeps its own ring. Proposed and archived through OpenSpec
  (`openspec/specs/interaction-states`).
