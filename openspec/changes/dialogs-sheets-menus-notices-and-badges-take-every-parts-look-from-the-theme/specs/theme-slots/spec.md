## ADDED Requirements

### Requirement: The surfaces', menus', notices' and badges' slots are a record per component whose parts are part looks

`ModalTheme` SHALL hold a record for each of `Dialog`, `BottomSheet` and `Drawer`, `MenuTheme` for `Popover`, `Menu`
and `Tooltip`, `NoticeTheme` for `Toast`, `Banner` and `Consent`, and `BadgeTheme` for `Badge`, `Avatar` and
`EmptyState`, each naming its parts as `PartStyle`s, the conditions laid over them, and the look it enters from and
leaves to where it is a layer. A component SHALL lay them in one order: layer by layer, from the slot's default to the
instance's `style:`, the part at rest, then each condition the part is in, in the order its record declares them.
Inside a part, hover, focus, pressed and disabled SHALL be the part's own diffs.

#### Scenario: A dialog's parts

- **WHEN** a theme states `Dialog = new() { Container = new() { Background = cream }, Title = new() { Role =
  TypeRole.Heading }, Scrim = new() { Background = navy } }` and a page opens a dialog
- **THEN** its surface is cream, its title is drawn in the heading role and its scrim is navy, on the web and on
  Photon

#### Scenario: A menu item under the pointer, and disabled

- **WHEN** a theme states `Menu = new() { Item = new() { Hover = new PartDiff { Background = pale }, Disabled = new
  PartDiff { Opacity = 0.5f } } }`
- **THEN** a hovered item is filled pale, a disabled item is drawn at 0.5 and takes no hover, and no other part of the
  panel changes

#### Scenario: The item the keys stand on

- **WHEN** the same theme states `Menu.Highlighted.Item.Background` and the down arrow is pressed twice in an open
  menu
- **THEN** the second item takes that fill, the first loses it, and the panel keeps the focus

#### Scenario: A destructive item

- **WHEN** a theme states `Menu.Destructive.Label.Foreground` in a colour and a menu holds a destructive item with
  an icon
- **THEN** that item's label takes the colour, its icon takes `Menu.Destructive.Icon`'s, and every other item is
  drawn at rest

#### Scenario: A colour by status

- **WHEN** a banner of `Variant.Warning` and one of `Variant.Success` are drawn under a theme whose
  `Banner.Container` fills every status with `ColorRole.Subtle`
- **THEN** each takes its own status's subtle colour

#### Scenario: One status drawn another way

- **WHEN** the same theme states `Banner.Container.Destructive` with a border of 2 in `ColorRole.Base`
- **THEN** a destructive banner has that border and a warning one has none

#### Scenario: A scrim recoloured once

- **WHEN** a theme recolours `Scrim` and states no slot
- **THEN** a dialog's, a sheet's and a drawer's scrim take the new colour

### Requirement: A part a theme does not draw states no size

A part of these components whose look, after every layer is laid, states a width or a height of zero SHALL NOT be
built, and the row or the column that would hold it SHALL leave no gap for it.

#### Scenario: A toast with no status mark

- **WHEN** a toast is drawn under a theme whose `Toast.Mark` states a width and a height of 0
- **THEN** no mark is drawn, and the toast's text starts where the mark would, on the web and on Photon

#### Scenario: The default draws it

- **WHEN** the same toast is drawn under `PhotonTheme`
- **THEN** its mark is 8 across in its status's colour, as before

### Requirement: A drawer's width is its slot's where the app states none

`Drawer(width:)` SHALL be optional, and a drawer that states none SHALL take `ModalTheme.Drawer.Container`'s width.

#### Scenario: A theme's drawer

- **WHEN** a theme states a drawer 360 wide and a page opens `Drawer(content, open: true)`
- **THEN** the panel is 360 wide

#### Scenario: The app's own

- **WHEN** the same page opens `Drawer(content, open: true, width: 280)`
- **THEN** the panel is 280 wide

### Requirement: The four slots have defaults that state the SDK's own looks in roles

`ModalTheme.Default`, `MenuTheme.Default`, `NoticeTheme.Default` and `BadgeTheme.Default` SHALL state what the
thirteen components drew before this change, each colour a role of the theme in hand, and `PhotonTheme` SHALL answer
them. A theme that answers none of the four SHALL be drawn by them.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix and the goldens of the thirteen components are produced under `PhotonTheme`
- **THEN** every golden of a part at rest is pixel for pixel what it was, and every cell of the matrix is byte for
  byte what it was except for what states a layer's exit

#### Scenario: A theme of its own that answers no slot

- **WHEN** a theme answers its own `Surface` and `Colors(Variant.Destructive)` and none of the four slots, and a
  dialog and a count badge are drawn under it
- **THEN** the dialog stands on that surface and the badge takes that destructive colour

### Requirement: Material's dialog, sheets, menu, tooltip, snackbar and badge are drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the
dialog, the modal bottom sheet, the modal drawer's surface, the menu, the plain tooltip, the snackbar and the badge,
each part in each state the files state, its scrim at the scrim token's opacity in both schemes, and SHALL offer the
rich tooltip as a named style. Where the token files state no value and another of Google's sources does, the package
SHALL state that source's and say so.

#### Scenario: A dialog

- **WHEN** a dialog is drawn under `MaterialTheme`
- **THEN** its surface is `SurfaceContainerHigh` with corners of 28, its headline is Headline small in `OnSurface`
  and its body Body medium in `OnSurfaceVariant`

#### Scenario: The scrim in dark

- **WHEN** a bottom sheet is open under `MaterialTheme` in the dark scheme
- **THEN** its scrim is the scrim role at 0.32, as in the light scheme

#### Scenario: A bottom sheet's handle

- **WHEN** a bottom sheet is drawn under `MaterialTheme`
- **THEN** its surface is `SurfaceContainerLow` with its two top corners at 28, and its handle is 32 by 4 in
  `OnSurfaceVariant`

#### Scenario: A snackbar

- **WHEN** a toast with an action is drawn under `MaterialTheme`
- **THEN** it stands on `InverseSurface` with no status mark, its text is `InverseOnSurface` and its action
  `InversePrimary`

#### Scenario: A badge

- **WHEN** a dot badge and a count badge are drawn under `MaterialTheme`
- **THEN** the dot is 6 across and the count 16 tall in Label small, both in the error colour

## MODIFIED Requirements

### Requirement: The surfaces, menus, notices, progress and cards read their theme slots

The Dialog, the BottomSheet and the Drawer SHALL read `IAppTheme.Modal`, the Popover, the Menu, the ContextMenu and
the Tooltip `IAppTheme.Menu`, the Toast, the Banner and the cookie consent card `IAppTheme.Notice`, the
ProgressBar, PullToRefresh and the Skeleton `IAppTheme.Progress`, and the Card `IAppTheme.Card`, in the
slot order, on the web and on Photon. A member a slot leaves null SHALL be the slot record's `Default`'s where it has
one, and the component's own value where it has none.

#### Scenario: A value in a family's slot

- **WHEN** a theme's slot names a dialog's maximum width, a popover's padding, a toast's mark, a bar's
  height or a card's border
- **THEN** the web's lowering writes it and Photon's layout places it, and under `PhotonTheme` neither
  does

#### Scenario: A colour a role gives

- **WHEN** a theme recolours `TextPrimary` over `PhotonTheme`
- **THEN** a Tooltip's fill and a Toast's fill take the new colour, because the slots' defaults name the role and
  `PhotonTheme` and `MaterialTheme` state a colour of their own only where their language has one

#### Scenario: Material 3

- **WHEN** a Card is drawn under `MaterialTheme`
- **THEN** its corner is Material 3's medium one, 12dp
