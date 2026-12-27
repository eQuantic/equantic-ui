## ADDED Requirements

### Requirement: The code of a type that stays on the server is in no module

A type the build writes no module for, because it or a class it derives from is marked `[ServerOnly]` or is an
attribute, or because it is declared inside such a type, SHALL have none of its code in any module, whichever type
that crosses takes a member of it. A default that an interface declared inside such a type gives, a method, a
property, an indexer or an event, its own or one of another interface's it implements, SHALL be no member of the twin
of a class, a record, a struct, a component or a nested type that takes it, directly, through an interface that
crosses or in a project the app references, nor SHALL a helper such a default calls. The type that takes it SHALL
cross without the member, and a member that type declares itself SHALL cross.

Client code that uses such a member SHALL fail the build with EQ2010 where it is written, naming the member, when the
receiver can be a type that takes it: a call, a method group, a read or a write of a property or an indexer, the count, the
indexer and the slice that `^` and a range call, a property pattern, an entry of an initializer over what a member holds, a
subscription, a deconstruction, a `using`, a `foreach`, a sequence handed to a method or a constructor .NET or the SDK
declares, the equality of a record that holds such a type, and a value whose text .NET asks through `IFormattable`, in an
interpolation, as an argument of `string.Format`, an array's elements included, or in `Convert.ToString`. That text SHALL be
refused too where the method that answers it is marked `[ServerOnly]`. An array, and a sequence LINQ makes, is no type that
takes it, and SHALL be walked whatever the build holds.

A glyph and a resource text a class that stays declares SHALL be refused where client code names them, the text SHALL be in no
catalog the browser reads, and a constant SHALL be read as its value. So SHALL the default value of a parameter, which C# copies to the
caller, and an enum, which is names and numbers and holds no code, SHALL cross. A plain class that derives from a class
declared inside a type that stays SHALL be refused with EQ2010 where client code names it, and a record where it is declared.

#### Scenario: Every way a body reaches a module, against every way a type is kept

- **WHEN** a class, a static class, a struct, a record, a generic class or a component is marked `[ServerOnly]`, by its name, through an alias, on another declaration of the partial type, on a class it derives from or on a type around it, or is an attribute class, and it declares interfaces with defaults, classes, records, structs, static classes, exceptions and components, and types outside it take the defaults
- **THEN** the build succeeds, every type outside crosses, and no module holds any of the code, in the app as in a referenced project, while the same types with nothing marked have all of it in modules

#### Scenario: Client code uses what a type took

- **WHEN** `[ServerOnly] public class Vault { public interface IA { string Go() => "s"; } }`, `public interface IB : Vault.IA { }` and `public class T : IB { }`, and a page writes `((IB)t).Go()`, `t?.Go()`, the group `t.Go` or a call through a type parameter constrained to `IB`, or the member is a property, an indexer, an event or a `Deconstruct` and the page uses that
- **THEN** each fails the build with one EQ2010 on the page's line naming `Vault.IA`'s member, in the app as in a referenced project, and so do `t[^1]`, `t[1..]` and `new Holder { B = { Go = "x" } }` where the count, the slice, the indexer or `Go` is the kept interface's

#### Scenario: A contract that crosses, answered by a kept interface

- **WHEN** `Vault.IA : IRoot` implements `IRoot.Go()` by default, `T : Vault.IA`, and a page calls `Go()` on an `IRoot`, or a default of `IRoot` that `T` takes calls it
- **THEN** the build fails with EQ2010 naming both `IRoot.Go` and `Vault.IA.Go`, at the page or at the default of `IRoot`, and so it does for `IComparable<int>.CompareTo`, `IDisposable.Dispose` in a `using`, `IEnumerable<int>.GetEnumerator` in a `foreach`, in `string.Join(",", t)`, `new List<int>(t)` and `set.UnionWith(t)`, `IEquatable<T>.Equals` in `a == b` over a record that holds a `T`, and `IFormattable.ToString` in `$"{t}"`, `string.Format("{0}", t)` and `Convert.ToString(t)`

#### Scenario: An array beside a sequence that stays

- **WHEN** a class takes the `IEnumerable.GetEnumerator()` a kept interface gives, and a page walks an `int[]` or `numbers.Where(…)`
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
