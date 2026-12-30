## MODIFIED Requirements

### Requirement: The text of a value the browser holds as data is .NET's

The text of such a value, from `ToString()`, an interpolation hole or a concatenation, SHALL be
the text .NET writes for it, held as its own type, as an `object` or an interface, in a list or a tuple of objects, and by code of the app's
that takes it as a type parameter.

#### Scenario: ToString and an interpolation hole

- **WHEN** a component's browser-side code evaluates `Color.FromRgba(1, 2, 3, 4).ToString()` and
  `$"{Color.FromRgba(1, 2, 3, 4)}"`
- **THEN** both are `Color { R = 1, G = 2, B = 3, A = 4 }`

#### Scenario: Held as an object

- **WHEN** it evaluates `object o = Color.White;` and writes `"" + o`, `o.ToString()`, `string.Join("|", new object[] { o })` and `new List<object> { o }[0]`
- **THEN** each is `Color { R = 255, G = 255, B = 255, A = 255 }`, as in .NET; they were `[object Object]`
