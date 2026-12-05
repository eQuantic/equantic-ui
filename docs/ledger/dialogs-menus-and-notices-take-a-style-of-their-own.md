- **2026-11-29 · Dialogs, menus and notices take a style of their own**: `Avatar`, `Badge`, `EmptyState`, `Banner`,
  `Toast`, `CookieConsent`, `Dialog`, `BottomSheet`, `Drawer`, `Menu`, `ContextMenu`, `Popover` and `Tooltip` take
  their family's slot record as `style:`, laid over the theme's slot member by member, on the web, in the browser's
  twin and on Photon, and a `Menu` or a `ContextMenu` draws its items with an `itemBuilder` while each item's label
  stays its accessible name. `UI.Menu`, `UI.Popover` and `UI.BottomSheet` are new. Thirteen `style` entries leave
  the catalog's guard
  ([#1612](https://github.com/eQuantic/equantic-ui/issues/1612), the style and builders of
  [#1550](https://github.com/eQuantic/equantic-ui/issues/1550)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
