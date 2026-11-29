## MODIFIED Requirements

### Requirement: A colour resolves at the system's contrast level

Every colour token SHALL resolve with a `ContrastLevel` beside the `ThemeMode`, and the level SHALL be
read from the system on every target where the system offers one: Increase Contrast on iOS and
macOS, the contrast level on Android 14 and later, and `prefers-contrast: more` in the browser. A
token without a More pair SHALL resolve to its Standard pair. An app SHALL state nothing to get it.
A token of the app's own SHALL step up as a theme's does, on every target, whether or not the theme
states a More pair of its own.

#### Scenario: A fill the theme steps up

- **WHEN** Photon paints PhotonTheme's dark Primary fill with the host at `ContrastLevel.More`
- **THEN** it paints `#AED5FE`, the handoff's More leg, where Standard paints `#76BAFF`

#### Scenario: Muted text in the browser

- **WHEN** the browser reports `prefers-contrast: more` on a page of an app using PhotonTheme
- **THEN** every element painted in Muted text paints `#475261` in light and `#C5D1DF` in dark

#### Scenario: A theme without a More palette

- **WHEN** an app's theme states no More pair for any token
- **THEN** its own colours paint the same at both levels, and its stylesheet flips only the contrast toggles under the query

#### Scenario: An app's own token

- **WHEN** a text and a tile are tinted by an app's token with a More pair, under a theme with no More palette
- **THEN** Photon paints them in the More leg at `ContrastLevel.More`, and the browser paints them in the More pair under `prefers-contrast: more`, in both modes
