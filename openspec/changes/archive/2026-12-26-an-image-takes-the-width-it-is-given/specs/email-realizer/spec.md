## ADDED Requirements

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
