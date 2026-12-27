## ADDED Requirements

### Requirement: An unboxing refuses a value of another type

An explicit unboxing conversion the bound tree shows SHALL refuse, with .NET's InvalidCastException and at the
point C# runs it, a value that cannot be a boxed value of its target type: for an integer, a value that is not
an integer of the target's kind inside its range; for a `double` and a `float`, a value that is not a number;
for a `decimal`, a value that is not a decimal; for a `char`, a value that is not one UTF-16 code unit; for a
`bool`, a value that is not a boolean; for an enum, a value that is not of its underlying type; and for a struct
or a record struct of the app's, a value that is not an instance of it. A nullable target SHALL let null
through and check a value as its underlying type is checked, and a target that is not nullable SHALL refuse
null with a NullReferenceException. A value the browser holds alike for two types SHALL pass: an int and a
double of one value are one number, and a char and a string of one character one string.

#### Scenario: An unboxing named before an argument written after it

- **WHEN** browser-side code runs `Calls.Pair(b: (int)o, a: Seq.Int(1))` over `object o = "text"`, inside a `try`
  that catches the InvalidCastException
- **THEN** the unboxing throws before `Seq.Int(1)` runs, as in .NET; the twin passed the string on and ran it

#### Scenario: A fraction is no int

- **WHEN** browser-side code unboxes `object o = 1.5;` with `(int)o`, `(int?)o` and `(Tone)o`
- **THEN** each throws an InvalidCastException, as in .NET; each handed `1.5` on

#### Scenario: A struct of the app's takes only itself

- **WHEN** browser-side code unboxes `object o = new Duo(1);` with `(Point)o`, and `object p = new Point(3);` with `(Point)p`
- **THEN** the first throws an InvalidCastException and the second gives the point, as in .NET

#### Scenario: What the browser holds alike

- **WHEN** browser-side code unboxes `object o = 2;` with `(double)o`
- **THEN** it gives `2`, where .NET throws: an int and a double of one value are one number in the browser, the
  limit the wiki states
