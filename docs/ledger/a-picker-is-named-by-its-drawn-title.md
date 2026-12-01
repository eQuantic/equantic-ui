- **2026-12-01 · A picker is named by its drawn title**: a combobox, the trigger a listbox hangs from, joins #1916's
  nameable controls on the server's lowering, the browser's and Photon's semantics, so a `TimePicker`'s title, and a
  `DateTimePicker`'s time title, name the picker by the words they draw, an app's own component included, where the
  SDK's "Choose a time" named it and an app had to repeat the title in `semanticLabel`. `Select` takes `title:` and
  `semanticLabel:` where it took `label:`, and `TitleHidden` where it took `LabelHidden`, refused with no name, and
  its title is read where it stands as a field's is
  ([#2061](https://github.com/eQuantic/equantic-ui/issues/2061), under
  [#1548](https://github.com/eQuantic/equantic-ui/issues/1548)).
