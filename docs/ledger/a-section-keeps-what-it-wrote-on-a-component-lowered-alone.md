- **2026-12-23 · A section keeps what it wrote on a component drawn again alone.** In a browser, a component whose own
  state changed got its parents' work back as a difference, and what a parent writes by reading its child is a rule and not
  a difference. Text in a right-to-left section flipped to the page's direction when the component's own inner direction
  went, and a sorted or dragged item that stopped being a button could be picked up neither from the keyboard nor, by the
  order of the styles, with a pointer. The rule is now kept with the component and asked again of what it draws, so a press
  inside a section still draws that component alone ([#2309](https://github.com/eQuantic/equantic-ui/issues/2309)).
