- **2026-11-30 · Buttons, chips, checkboxes and radio groups take the developer's own content**: a Task under #1547
  ([#1607](https://github.com/eQuantic/equantic-ui/issues/1607)). A button, a submit, a chip, a checkbox and a radio
  group took what they show as a string. `Button`, `FormSubmit` and `Chip` now take a `child` node, `Checkbox` a
  `title` node and `RadioGroup` a `title` node, each drawn in the look the control's box states (#1577), so a string
  or a bare `Text` looks as it always did and a node of the app's own keeps its own look. A chip takes an `avatar`,
  in whose place a selected filter chip draws its check, so it keeps its width when it toggles. A control is named by
  the words of its content on both targets, so a child that is a component of the app's own still names it. A titled
  checkbox is named by its title, a part inside it, so a heading beside a list of checkboxes names the group around
  them, and a radio group is named by its heading through #1916's part, a radio group now being a nameable control in
  that rule; a disabled one, one with no handler and one with no options are no group, and their heading stays text.
  The `label` parameters and members of those five controls are gone, a preview break with one migration line each.
