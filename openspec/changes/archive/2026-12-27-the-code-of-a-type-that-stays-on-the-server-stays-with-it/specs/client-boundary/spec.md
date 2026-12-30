## ADDED Requirements

### Requirement: The code of a type that stays on the server is in no module

A type the build writes no module for, because it or a class it derives from is marked `[ServerOnly]` or is an
attribute, or because it is declared inside such a type, SHALL have none of its code in any module, whichever type
that crosses takes a member of it. A default that an interface declared inside such a type gives, a method, a
property, an indexer or an event, its own or one of another interface's it implements, SHALL be no member of the twin
of a class, a record, a struct, a component or a nested type that takes it, directly, through an interface that
crosses or in a project the app references, nor SHALL a helper such a default calls. The type that takes it SHALL
cross without the member, and a member that type declares itself SHALL cross.

A component and a static class declared inside a type that crosses SHALL be kept by the same question, asked of the type and not
of the word on one declaration: marked through an alias, on another declaration, in the same file or in another, or on a class it
derives from, one has no module, and client code that names it SHALL fail the build with EQ2010.

Client code that uses such a member SHALL fail the build with EQ2010 where it is written, naming the member, when the
receiver can be a type that takes it: a call, a method group, a read or a write of a property or an indexer, the count, the
indexer and the slice that `^` and a range call, a property pattern, an entry of an initializer over what a member holds, a
subscription and a deconstruction. A sealed member of such an interface, which no type that takes it can hold, SHALL be
refused the same way.

A contract of the SDK's, and one of .NET's to walk a sequence, to compare, to order, to dispose and to write a text
(`System.Collections`, `System.Collections.Generic`, `IDisposable`, `IAsyncDisposable`, `IEquatable<T>`, `IComparable` and
`IFormattable`), is one the browser calls for itself, with no name in the code that says so. Any other of .NET's
(`IProgress<T>`, `ICloneable`) is called where the code says so, and SHALL be asked there, as a contract of the app's is. A type that has a member of such a contract only from an
interface that stays SHALL be refused with EQ2010 once, naming the contract and the interface: a plain class where client code
names it or the browser makes it again on what the server sent, at the member that holds it or the type a Server Action returns,
and a record, a struct or a component, whose value the browser rebuilds or draws with its class where no code names
it, where it is declared, at the interface that brings the contract. The code beside it SHALL be asked nothing: a walk, a disposal, an order or a text over an array, a list, what LINQ makes or the contract
itself SHALL build, whichever types take the interface. The non-generic walk of a type that has the generic one SHALL be no
such member, since the browser asks nobody for it.

A glyph and a resource text a class that stays declares SHALL be refused where client code names them, the text SHALL be in no
catalog the browser reads, and a constant SHALL be read as its value. So SHALL the default value of a parameter, which C# copies to the
caller, and an enum, which is names and numbers and holds no code, SHALL cross. A plain class that derives from a class
declared inside a type that stays SHALL be refused with EQ2010 where client code names it, where the browser makes it again and
where client code calls a method of that base or reads a field of it off a value, a property being what the server sent, and a record where it is declared.

#### Scenario: Every way a body reaches a module, against every way a type is kept

- **WHEN** a class, a static class, a struct, a record, a generic class or a component is marked `[ServerOnly]`, by its name, through an alias, on another declaration of the partial type, on a class it derives from or on a type around it, or is an attribute class, and it declares interfaces with defaults, classes, records, structs, static classes, exceptions and components, and types outside it take the defaults
- **THEN** the build succeeds, every type outside crosses, and no module holds any of the code, in the app as in a referenced project, while the same types with nothing marked have all of it in modules

#### Scenario: Client code uses what a type took

- **WHEN** `[ServerOnly] public class Vault { public interface IA { string Go() => "s"; } }`, `public interface IB : Vault.IA { }` and `public class T : IB { }`, and a page writes `((IB)t).Go()`, `t?.Go()`, the group `t.Go` or a call through a type parameter constrained to `IB`, or the member is a property, an indexer, an event or a `Deconstruct` and the page uses that
- **THEN** each fails the build with one EQ2010 on the page's line naming `Vault.IA`'s member, in the app as in a referenced project, and so do `t[^1]`, `t[1..]` and `new Holder { B = { Go = "x" } }` where the count, the slice, the indexer or `Go` is the kept interface's

#### Scenario: A contract that crosses, answered by a kept interface

- **WHEN** `Vault.IA : IRoot` implements `IRoot.Go()` by default, `T : Vault.IA`, and a page calls `Go()` on an `IRoot`, or a default of `IRoot` that `T` takes calls it
- **THEN** the build fails with EQ2010 naming both `IRoot.Go` and `Vault.IA.Go`, at the page or at the default of `IRoot`

#### Scenario: A contract the browser calls for itself

- **WHEN** `Vault.IA : IDisposable` implements `IDisposable.Dispose()` by default, `class T : Vault.IA`, and a page makes a `T` in a `using`, hands it to a method that takes an `IDisposable` or only constructs it, or `Vault.IA` does it for the walk of `IEnumerable<int>`, for `IComparable<T>`, `IComparer<int>`, `IEquatable<T>` or `IFormattable`, or for an `IClock` of the SDK's
- **THEN** the build fails with one EQ2010, on the page's line that names `T`, naming the contract's member and `Vault.IA`, and for `record T : Vault.IA`, a `struct`, a `record struct` or a component at `Vault.IA` in its declaration, one the page only receives from a Server Action included
- **AND** it builds where `T` declares the member itself, and where only a Server Action makes a `T`

#### Scenario: The code beside a contract that stays

- **WHEN** classes take from kept interfaces the walk of a sequence, the `Dispose()` of an enumerator and the text of a value, and a page that names none of them walks an `int[]`, a list, a set or `numbers.Where(…)`, sorts a list, disposes an `IDisposable` or writes an `IFormattable` in a text
- **THEN** the build succeeds

#### Scenario: What a type answers by itself

- **WHEN** `T : IB` declares its own `Go()`, or the page's code runs in a Server Action or in a `[ServerOnly]` member, or only writes `nameof(t.Go)`
- **THEN** the build succeeds

#### Scenario: A glyph and a constant of a class that stays

- **WHEN** a page shows `Icon(Vault.G)` where `[ServerOnly] class Vault` declares the glyph `G`, or `Text(Vault.Name)` of a `const string`
- **THEN** the glyph fails the build with one EQ2010 at the page and is in no module, and the constant is read as its value, and so is the default value of a parameter a kept interface's method declares

#### Scenario: A resource class that stays

- **WHEN** a page reads `Strings.Key`, alone or as the template of `string.Format`, of a resource class marked `[ServerOnly]`
- **THEN** the build fails with one EQ2010 at the page, and no catalog holds the text

#### Scenario: A class over a base that stays

- **WHEN** a page constructs `T : Vault.Base`, or a class derived from `T`, where `[ServerOnly] class Vault` declares `Base`
- **THEN** the build fails with one EQ2010 at the page naming `Vault.Base`, and a Server Action that constructs it builds, while `record T(int C) : Vault.Base` fails it where the record is declared, with or without arguments for the base
- **AND** a page that reads `t.Go()` of `Vault.Base` off a parameter fails it there, and one that reads a member `T` declares, or a property of the base, builds

#### Scenario: A component inside a type that crosses

- **WHEN** a class, a static class, a record, an interface, a component or a type inside another declares a component marked `[ServerOnly]` by its name, through an alias, on another declaration of it or on a class it derives from
- **THEN** no module holds its code, and a page that constructs it fails the build with one EQ2010, while the same component with nothing marked has a module

#### Scenario: A class the browser makes again

- **WHEN** a component's `PrefetchAsync` loads a `T : Vault.IA` into a member, or a Server Action returns it, alone or in a list, and the code the browser runs calls a method of `T`
- **THEN** the build fails with one EQ2010 at the member's type, or at the type the action returns, and it builds where the page reads only what the server sent of it

#### Scenario: A contract the browser never calls for itself

- **WHEN** `Vault.IA : IProgress<int>` implements `Report` by default and `T : Vault.IA` is a class or a record
- **THEN** a page that makes a `T` builds, and one that calls `Report` on an `IProgress<int>` fails with one EQ2010 naming `Vault.IA.Report`
