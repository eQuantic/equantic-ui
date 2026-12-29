## ADDED Requirements

### Requirement: An operator of a compiled type is translated, or fails the build

An operator or a conversion declared by a type the compilation holds no source of and the runtime has no twin of, one of .NET's or
of a package's, SHALL be written only where the browser answers it as .NET does. Those it does answer SHALL be a list of
signatures, never of types, and each SHALL have a conformance row that runs on both sides. Any other SHALL fail the build with
EQ2004 where it is applied, naming the operator and what to write instead, and SHALL never be written as JavaScript's own operator
or as its operand alone. It SHALL be refused wherever C# applies it: an operator's token, a compound assignment, a step, a cast, an
implicit conversion, the element of a `foreach` or of a collection expression, and the equality of a tuple's items, whose operator
is the one C# applies to the two, a `!=` where the page writes one. A compound assignment over a type that only converts to a number and
back SHALL apply the two conversions around the number's operator, a shift of a number narrower than an int computed as an int. One over
a nullable of such a type or over one that converts to a text, and a step (`price++`), SHALL fail the build with EQ1004 and say to write
the assignment out, in a form that builds and computes the same. A tuple's item whose operator answers no bool SHALL be asked for its
truth as C# asks it. A comparison
with a null that stands for no value of the type SHALL be written for every type, a null item of a tuple included. The equality the C# compiler writes for a package's record SHALL compare the values.
An operator that the base library declares and that is on neither side SHALL fail the compiler's own tests.

#### Scenario: A number the browser has no type for

- **WHEN** a page computes `(Half)0.1 + (Half)0.2`, `(Int128)5 / 2` or `new BigInteger(5) / 2`
- **THEN** the build fails with EQ2004, naming the operator and the type to hold the value as, where the page showed
  0.30000000000000004, 2.5 and 2.5

#### Scenario: Values the server sent

- **WHEN** a page adds two `Vector2` a prefetch loaded, or asks whether one `Version` it loaded is under another
- **THEN** the build fails with EQ2004, where the page showed `[object Object][object Object]`, and compared two texts

#### Scenario: An operator the browser answers

- **WHEN** a page subtracts two dates, compares two `Guid` with `<`, or makes an `ArraySegment<int>` of an array
- **THEN** the build succeeds, and it answers as .NET does

#### Scenario: A value read out of JSON

- **WHEN** a page reads `(int)node["count"]` and `(string?)node["name"]` out of a `JsonNode` the server sent, and `(int)node["name"]`
- **THEN** it has the number and the text, and the last throws `InvalidOperationException` as in .NET, where the browser answered the
  text, and `(long)node["count"]` fails the build with EQ2004

#### Scenario: What JSON does not say of a value

- **WHEN** a page reads `(double)node` where it made the node from an `int`, or `(int)node["count"]` over `{"count":3.0}`
- **THEN** it has the number, where .NET throws: the browser holds the JSON, which says neither the C# type nor how the number was
  written

#### Scenario: Whether there is a value

- **WHEN** a page asks `uri == null`, `half != null` over a `Half?`, or `value == null` over a value of a type parameter
- **THEN** the build succeeds, and it answers whether there is a value

#### Scenario: A null item of a tuple

- **WHEN** a page asks `(uri, count) == ((Uri?)null, 1)`
- **THEN** the build succeeds, and it answers whether there is an address and the count is 1

#### Scenario: A null beside another item

- **WHEN** a page asks `(double.NaN, none) == (double.NaN, null)`, where `none` is an `int?` that holds nothing
- **THEN** the answer is false, as in .NET, a `NaN` being equal to none, where the browser answered true

#### Scenario: A number a type converts to

- **WHEN** a struct `Cents` converts to an int and back, both implicitly, and a page writes `price += 5`
- **THEN** `price` is a `Cents` of five more, as in .NET, where the page showed `[object Object]5`, and `price++` fails the build and
  says to write `price = price + 1`

#### Scenario: The time between two times of day

- **WHEN** a page computes `new TimeOnly(1, 0) - new TimeOnly(23, 0)`
- **THEN** it is two hours, as in .NET, where the browser answered `NaN`

#### Scenario: The next .NET

- **WHEN** a version of .NET brings an operator nobody has translated
- **THEN** a page that applies it fails to build, and no page shows what JavaScript answers for it
