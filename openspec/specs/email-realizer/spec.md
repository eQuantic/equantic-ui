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
height to the client, as before. An image drawn in its file's own shape, within a pixel, and outside a `Row`, SHALL
also say `max-width: 100%; height: auto`, so that it is never wider than the sheet, and its attributes SHALL stay in
pixels. An image in another shape, or whose file's shape is not stated, SHALL keep both numbers.

#### Scenario: A logo at a width

- **WHEN** an email draws `Image(new ImageSource("https://example.com/logo.png", 264, 70), width: 132, label: "Example")`
- **THEN** the message holds `<img … width="132" height="35" … style="display: block; border: 0; width: 132px; max-width: 100%; height: auto">`

#### Scenario: A fill in an email

- **WHEN** an email draws `Image(new ImageSource("https://example.com/hero.jpg", 1200, 600), SizeValue.Fill)`
- **THEN** a `NotSupportedException` names `https://example.com/hero.jpg` and a width in dp

#### Scenario: Two numbers, as before

- **WHEN** an email draws `Image("https://example.com/logo.png", 132, 35, label: "Example")`
- **THEN** the message is the one it was before this change

#### Scenario: A face in another shape than its file

- **WHEN** an email draws `Image(new ImageSource("https://example.com/face.png", 640, 480), 60, 60)`
- **THEN** its style says `width: 60px; height: 60px` and no `max-width`

#### Scenario: A wide picture on a phone

- **WHEN** a message with an image of 1000 by 500 at a width of 500 is read on a screen of 390 px
- **THEN** the picture is as wide as the sheet's content, and half as tall

### Requirement: A message draws a colour, and a gradient over its own colour

An email SHALL draw a box's brush through `IBrushVisitor`. A solid SHALL be the cell's `background-color`, as before. A
gradient SHALL be written twice on the cell: as `background-color`, the mean colour of the gradient over its stops,
and over it as a `background-image` holding the gradient's `Sampled` stops in the function's plain form. A layered brush SHALL write its lowest solid or gradient's colour and its topmost gradient.
A pattern SHALL write nothing, and SHALL stand in the email's baseline with the issue that decides it.

#### Scenario: A gradient in a client that draws one

- **WHEN** a box with `Background = Brush.Linear(GradientDirection.ToRight, black, white)` is rendered to a message
- **THEN** its cell carries a `background-color` of the mid grey and a `background-image` of `linear-gradient(to right, …)` with
  the two stops

#### Scenario: A grid

- **WHEN** a box with `Background = new GridPattern(56, line)` is rendered to a message
- **THEN** its cell carries no background, and the render does not throw

### Requirement: A message fits the screen it is read on

`EmailRenderer` SHALL draw the sheet as wide as the screen less its margins, and 600 px at most. The sheet SHALL state 600 in its `width`
attribute and in its inline style, for an engine that reads neither `max-width` nor `table-layout`. A word longer than the sheet SHALL
break inside it. In a `Row` with more than one child that states no width, or whose sized children and gaps
leave less than 80 px of a phone of 320, words SHALL stay whole.

#### Scenario: Two phones and a desktop

- **WHEN** a message holding a picture of 500 px, an address longer than the phone, and a list of names and values is read at 320, 390 and 1280 px
- **THEN** the page scrolls sideways at none of them, and the sheet is 296, 366 and 600 px wide

#### Scenario: A short word beside a long sentence

- **WHEN** a `Row` of the texts "Total" and a sentence of two lines is read at 320 px
- **THEN** "Total" stands on one line

#### Scenario: A short word beside a wide box

- **WHEN** a `Row` of the text "Sum" and a box of 200 px is read at 320 px
- **THEN** "Sum" stands on one line

### Requirement: A message names itself and states its sheet's padding

`EmailRenderer.Render` SHALL take an optional `title`, written escaped in the document's `<title>`, and an optional `padding`, which the sheet
keeps around the tree in the distances of the theme. Without them the title SHALL be empty and the padding 24 on every side.

#### Scenario: A title with markup in it

- **WHEN** a message is rendered with `title: "Ana & Rui <invited> you"`
- **THEN** its document holds `<title>Ana &amp; Rui &lt;invited&gt; you</title>`

#### Scenario: A band to the edge

- **WHEN** a message is rendered with `padding: EdgeInsets.Zero`
- **THEN** the sheet's cell says `padding: 0px`

### Requirement: A box in a message keeps its size and its ink

A box SHALL be written with its `Width` and its `Height` as attributes and as inline style, padding and border included. A side left out
SHALL follow from the other and `AspectRatio`. `MinWidth`, `MaxWidth` and `MinHeight` SHALL be written as style, `MinHeight` less the
padding and the border on the cell that carries it. The attributes SHALL be whole numbers, and 1 at least. Outside a `Row`, a box wider than the
place it stands in, in a `Link` or not, SHALL take that place's width. `MaxHeight` SHALL cap a stated height and never the content. A box with no child SHALL keep the
size it states. A text with no colour of its own SHALL take the `Foreground` of the nearest box above it that states one, across a section in
another theme as well, and the theme's `TextPrimary` when none does.

#### Scenario: Initials, and a swatch of colour

- **WHEN** a message holds a box of 60 by 60 around a text, and an empty box of 18 by 18
- **THEN** a browser draws them 60 by 60 and 18 by 18

#### Scenario: A card wider than the phone

- **WHEN** a message with a box of `Width = 480` is read at 390 px
- **THEN** the box is as wide as the sheet's content, and the page does not scroll sideways

#### Scenario: A floor with padding

- **WHEN** a box has `MinHeight = 100`, a padding of 10 and a border of 2, around one line of text
- **THEN** a browser draws it 100 px tall

#### Scenario: The nearest ink

- **WHEN** a box of one foreground holds a text, and a box of another foreground around a second text
- **THEN** each text is drawn in the foreground of its own box

### Requirement: A message draws the image it carries

An image's address SHALL be an absolute `http` or `https` one, or a `cid:` naming a part of the same message (RFC 2392). A `cid:` with no name, and
a link to a `cid:`, SHALL be refused with `NotSupportedException`.

#### Scenario: A logo inside the message

- **WHEN** an email draws `Image(new ImageSource("cid:mark@example.com", 408, 88), width: 204, label: "Example")`
- **THEN** the message holds `src="cid:mark@example.com" width="204" height="44"`

### Requirement: The plain text says each thing once

The plain-text part SHALL write a link whose words are its address once, whatever the query of a `mailto:` holds, and SHALL leave out a text
with `ExcludeFromSemantics`. A child of a `Column` that says nothing SHALL add no blank line.

#### Scenario: An address in a sentence

- **WHEN** a text holds the run `ana@example.com` with the destination `mailto:ana@example.com?subject=Hello`
- **THEN** the plain text says `ana@example.com` and no address after it

#### Scenario: A web address in another case

- **WHEN** a link says `https://example.com/invite/abc` and leads to `https://example.com/invite/aBC`
- **THEN** the plain text says both

#### Scenario: Initials in place of a picture

- **WHEN** a column holds a heading, the initials "AR" with `excludeFromSemantics: true`, and a sentence
- **THEN** the plain text is the heading, one blank line and the sentence
