## ADDED Requirements

### Requirement: An image built from constants that needs an aspect nobody states is a build error

The analyzer the web SDK's generator and the native SDK's generator both carry SHALL report EQ3109, an
error, where a call to `Image`'s constructor, or to a factory that mirrors it, hands `source` a `string`
constant, and either leaves `width` or `height` out (or writes `SizeValue.Hug` for it) with `aspectRatio`
left out or a constant 0, or leaves both out, whatever `aspectRatio` says: a string states no size, and a
ratio states a side only from the other one, so the image could only throw where it is built. The message
SHALL name the source, the axis left out and what to write: an `aspectRatio`, the other size, or a source
that states its size, a member of `Images` or an `ImageSource` built with one. A source that is not a
`string` constant, a call that gives both sizes, and a call that gives one size and an `aspectRatio` that is
not a constant SHALL NOT be reported: the constructor's own check holds them.

#### Scenario: A constant address that fills

- **WHEN** an app's code writes `Image("/images/hero.jpg", SizeValue.Fill)` or
  `new Image("/images/hero.jpg", height: 200)`
- **THEN** the build fails with EQ3109, naming `/images/hero.jpg` and the axis left out

#### Scenario: A ratio and no size

- **WHEN** an app's code writes `Image("/images/hero.jpg", aspectRatio: 1.5f)`
- **THEN** the build fails with EQ3109, naming both sides

#### Scenario: What is not reported

- **WHEN** the call is `Image("/images/hero.jpg", 640, 360)`, `Image("/images/hero.jpg", SizeValue.Fill, aspectRatio: 16f / 9)`,
  `Image(Images.Hero, SizeValue.Fill)`, `Image(photo.Url, SizeValue.Fill)` or
  `Image(new ImageSource("/images/hero.jpg", 1600, 900), SizeValue.Fill)`
- **THEN** nothing is reported

#### Scenario: A constant declared elsewhere

- **WHEN** the source is `const string Hero = "/images/hero.jpg";` and the call is `Image(Hero, SizeValue.Fill)`
- **THEN** the build fails with EQ3109

#### Scenario: A Photon app meets it too

- **WHEN** an app built with `eQuantic.UI.Sdk.Native` writes `Image("photo.png", SizeValue.Fill)`
- **THEN** its build fails with EQ3109
