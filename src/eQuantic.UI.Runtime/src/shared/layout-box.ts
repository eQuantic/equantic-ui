/** The class every layout box carries, a Box and a Row or Column alike, whose rule in the theme's stylesheet says
 * `box-sizing: border-box` and `pointer-events: auto` (#2283); the C# twin is `WebLoweringVisitor.LayoutBox`. */
export const LAYOUT_BOX = 'eq-box';

/** The class of the room a box a state resizes stands in (C# `WebLoweringVisitor.StateSlot`). */
export const STATE_SLOT = 'eq-slot';
