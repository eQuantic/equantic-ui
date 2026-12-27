## ADDED Requirements

### Requirement: A part's look is carried in a theme's values

A record of a theme's values SHALL be able to hold a `PartStyle`, and every type a part's look is made of: a
`PartDiff`, a `ThemeColor`, a `ThemeBrush` of any kind, a `ThemeBorder`, a list of `ThemeShadow`, corners, a size,
insets, a type style and a transition. Neither the analyzer (EQ3108) nor eqc (EQ2020) SHALL refuse it, and every
member SHALL be, in the browser, the value it was on the server. An abstract type the wire does not write by its
kind, a delegate, a node and an interface SHALL still be refused, naming the member.

#### Scenario: A package's record with a part look

- **WHEN** a package that the runtime provides declares `record VendorLook { public PartStyle? Label { get; init; } }`,
  a theme carries one whose `Label` states a fill that is a gradient of two roles, a border with one dashed side,
  a hover and a transition, and a page reads `context.Theme.Values.Get<VendorLook>()`
- **THEN** the app builds, and the look the page reads in the browser equals the one the server read, member by
  member

#### Scenario: A member added to a part's look later

- **WHEN** a later change adds a member to `PartStyle`
- **THEN** the crossing test fails naming that member until it comes back as itself in the browser

#### Scenario: A delegate is still refused

- **WHEN** a record of a theme's values declares `public Func<int, PartStyle> Pick { get; init; }`
- **THEN** the build fails with a diagnostic naming `Pick`, whichever SDK builds it

### Requirement: A record that says how it is laid over another merges with the theme's

A record of a theme's values that implements `IMergedValue` SHALL be laid over the record of its type the theme
carries, member by member, by `theme.With(values: [...])`, on every target; a member it leaves unstated SHALL be
the theme's. A record that does not implement it SHALL replace the one of its type, as before.

#### Scenario: One member restated for a section

- **WHEN** a theme carries a `ChartTheme` that states a title and a grid, and a section is wrapped in
  `Theme(context.Theme.With(values: [new ChartTheme { Title = other }]), child)`
- **THEN** a chart under it has the title `other` states and the grid the theme states, on the web and on Photon,
  and a chart beside the section has the theme's title

#### Scenario: A record of an app's own that does not say

- **WHEN** an app lays `inks with { Paper = other }` over its theme, and `Inks` implements no `IMergedValue`
- **THEN** the section reads that record whole, as it did
