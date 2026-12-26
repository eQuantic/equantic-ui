# email-realizer Specification

## Purpose
What `eQuantic.UI.Email` makes of a component for an inbox: the document every mail client
tolerates around the lowered tree, and the plain-text part walked from the same tree.

## Requirements

### Requirement: A message names its culture

`EmailRenderer.Render` SHALL take the message's culture as an optional `CultureInfo`. The document
SHALL name it on `<html lang>` by its IETF language tag, escaped as an attribute, so a legacy
.NET name such as `zh-CHS` is written `zh-Hans`, and SHALL name `en` when no culture
is given or the invariant culture is. The tree SHALL be rendered under the given culture, its formatting
and its lookup culture alike, so what a component writes in Build is in that culture, while every
length and color in the markup SHALL be written invariant. The caller's ambient cultures SHALL be in
force again when the render returns or throws.

#### Scenario: A Portuguese message

- **WHEN** an app renders a message with `culture: CultureInfo.GetCultureInfo("pt-BR")`
- **THEN** its HTML opens with `<html lang="pt-BR"`

#### Scenario: A legacy Chinese culture

- **WHEN** an app renders a message with `CultureInfo.GetCultureInfo("zh-CHS")` or `"zh-CHT"`
- **THEN** its HTML opens with `<html lang="zh-Hans"` or `<html lang="zh-Hant"`, the tags those names stand for

#### Scenario: No culture, or the invariant one

- **WHEN** an app renders a message with no culture, or with `CultureInfo.InvariantCulture`
- **THEN** its HTML opens with `<html lang="en"`

#### Scenario: The tree writes in the message's culture

- **WHEN** a component writes `$"{1.5}|{new DateTime(2024, 1, 15):d}"` in Build and the message is
  rendered in pt-BR, en-US and sv-SE
- **THEN** both parts read `1,5|15/01/2024`, `1.5|1/15/2024` and `1,5|2024-01-15`

#### Scenario: The markup does not change with the culture

- **WHEN** the same tree, with fractional lengths in its styles, is rendered in en-US, pt-BR, sv-SE,
  de-DE, ar-SA and fa-IR
- **THEN** the HTML is identical in all of them but for the `lang` attribute

#### Scenario: The ambient culture is restored

- **WHEN** a message is rendered in pt-BR while the caller's cultures are de-DE and fr-FR, and again for
  a tree whose render throws
- **THEN** the caller's cultures are de-DE and fr-FR after each

### Requirement: An image in an email is sized in pixels

The email realizer SHALL size an image by `width` and `height` attributes in pixels and the same two in its
inline style, as a mail client's engine reads them. A size the image leaves out SHALL be derived from the
other and the image's aspect, by the rule of the box, and written in pixels. An image whose width or height
is `SizeValue.Fill` or `SizeValue.WindowMinus` SHALL be refused with `NotSupportedException`, naming its
source and saying to give it a width in dp: a percentage on an image is measured against the file in
Outlook on Windows, and no client's engine is asked for an aspect. `ImageFit.Contain` SHALL keep leaving the
height to the client, as before.

#### Scenario: A logo at a width

- **WHEN** an email draws `Image(new ImageSource("https://example.com/logo.png", 264, 70), width: 132, label: "Example")`
- **THEN** the message holds `<img … width="132" height="35" … style="display: block; border: 0; width: 132px; height: 35px">`

#### Scenario: A fill in an email

- **WHEN** an email draws `Image(new ImageSource("https://example.com/hero.jpg", 1200, 600), SizeValue.Fill)`
- **THEN** a `NotSupportedException` names `https://example.com/hero.jpg` and a width in dp

#### Scenario: Two numbers, as before

- **WHEN** an email draws `Image("https://example.com/logo.png", 132, 35, label: "Example")`
- **THEN** the message is the one it was before this change
