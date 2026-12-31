## ADDED Requirements

### Requirement: A class over one of .NET's own is refused, unless the base gives it nothing

A class of the app's, or of a referenced project's, that derives from a class of .NET's the runtime has no twin of SHALL fail
the build at every site where client code names it, as one over a package's class does: with the code of the API where the base
is one only a server has, and with EQ2004 elsewhere, naming the base and the class and saying to keep a value of the base in a
member. A class nothing of the browser's names SHALL build. An exception SHALL extend the runtime's own. Where the base gives
its heir nothing, no member of an instance, no interface and only constructors that take nothing, the twin SHALL have no base.
The class SHALL then be what one with no base is: it says its own full name as text, and what a record or a server value holds of
it crosses with its members.
Which classes are which SHALL be read from the runtime and from the class, never from a list of names.

#### Scenario: A list

- **WHEN** a page shows `new Held().Kept` of `class Held : List<int>`
- **THEN** the build fails with one EQ2004 at the page, naming `List<int>` and `Held`, where eqc said nothing and the bundler could
  not resolve `./List`

#### Scenario: A stream

- **WHEN** a page shows `new Held().Kept` of `class Held : MemoryStream`
- **THEN** the build fails with one EQ2112 at the page, naming `MemoryStream`

#### Scenario: What an event carries

- **WHEN** a page raises an `EventHandler<RowPicked>` with `new RowPicked(3)` of `class RowPicked : EventArgs`
- **THEN** the build succeeds, and the handler reads the row .NET's does

#### Scenario: A class only the server uses

- **WHEN** a page keeps a `Journal : MemoryStream` and reads it in its Server Action alone
- **THEN** the build succeeds, and the page's module names no `Journal`

#### Scenario: Every class of .NET's

- **WHEN** a class derives from each public class of .NET's that is not sealed and has a constructor an heir reaches, and a page names
  each
- **THEN** each fails the build at the line that names it, or its module imports only modules the build writes
