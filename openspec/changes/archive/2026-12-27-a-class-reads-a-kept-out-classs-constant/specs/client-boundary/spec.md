## MODIFIED Requirements

### Requirement: A type the build writes no module for is refused where client code names it

A type of source, the app's or a referenced project's, for which the build writes no module because it
or a class it derives from is marked `[ServerOnly]` or is an attribute, or because it is declared inside
such a type, SHALL fail the build with EQ2010 at every site where client code writes its name: a call, a
static read, a name qualified by its namespace, a name with its type arguments, `using static`, a method group, a construction, an
operator, an extension's home, a type test, an `as`, a struct's zero, a local's annotation, a member's
annotation in a class or a record, and a Server Action's answer or parameter. So SHALL what builds or tests a value of
the type where the module writes none of its name, whatever holds the code: an exception made, caught or tested for, a
collection expression, and a `with`. Each site SHALL be told
once, and an annotation SHALL say the type's own name where the code says a `using` alias of it. A position the module writes as nothing SHALL be free: a component's field or parameter, which is
annotated `any`, a cast, a list of the type, a reference type's zero, the `nameof` operator, a string
literal that holds its name, a type argument of a component's or a class's base list, which a twin
does not write, a dictionary's key or value type, which a stub annotates `any` as it does the
dictionary, and a constant of the type, which is written as its value, in a component as in a class, a record, a
struct and a static class. An instance member of such a type read off a value,
which no twin holds, SHALL fail the build with EQ2010 at the read, naming the member, unless the value's
expression holds a refusal already, and so SHALL one C# reaches where the code writes no name of it: an indexer, a list
pattern's included, a record's own `Deconstruct`, and the `ToString` an interpolation or a concatenation calls. A component SHALL cross whatever it is marked, where it is not
declared inside a type that never crosses, except one marked `[ServerOnly]` over a class the browser has nothing of, which no
module could extend.

#### Scenario: The app's own server-only class

- **WHEN** the app declares `[ServerOnly] public static class Vault { public static string Key() => "k"; }` and a stateless or a stateful page shows `Vault.Key()`, in an expression body or a block
- **THEN** the build fails with one EQ2010 at the page, where it built and the browser threw `Vault is not defined`

#### Scenario: Every way of naming it

- **WHEN** a page names the app's `[ServerOnly]` types through `App.Model.Vault.Key()`, `Vault.Name`, `new Ledger()`, `Ledger.Open()`, `Key()` under `using static`, `Func<string> f = Vault.Key`, `"x".Sealed()` over a `[ServerOnly]` extension class, `new Secret("x")` of a `[ServerOnly]` record, `new Savings()` over a `[ServerOnly]` base, `o is Ledger`, `o as Ledger`, `default(Amount)` of a `[ServerOnly]` struct, a field of that struct, a local `Ledger? held`, `@nameof(Vault.Key())` of a method named `nameof`, or a Server Action that answers or takes a `Secret`
- **THEN** each fails the build with one EQ2010 at the page, in the app as in a referenced project

#### Scenario: A server-only generic class

- **WHEN** a page shows `Book<int>.Title()` of the app's `[ServerOnly] public class Book<T>`, by its name, its namespace or a using alias of `Book<int>`
- **THEN** the build fails with one EQ2010 at the page, where `Book<int>.Title()` built and named a class nothing wrote

#### Scenario: An attribute class

- **WHEN** a page shows `new MarkAttribute().Of` of the app's `class MarkAttribute : Attribute`
- **THEN** the build fails with EQ2010 at the page, where it built and named a class nothing wrote

#### Scenario: A struct's zero in a type that crosses

- **WHEN** `public static class Shop { public static Amount Price() => default; }` over a `[ServerOnly] struct Amount`, and a page shows `Shop.Price().V.ToString()`
- **THEN** the build fails with one EQ2010 at `Shop`'s file, where `Shop.Price()` answered undefined

#### Scenario: A member read off a value of it

- **WHEN** a page reads `ledger.Describe()`, `ledger.Total` or the group `ledger.Describe` off a `Ledger` parameter, `_ledger?.Describe()` off a field, `((Ledger)o).Total`, `secret.V` off a `[ServerOnly]` record, `amount.V` off a `[ServerOnly]` struct, or `Shop.Price().V`
- **THEN** each fails the build with one EQ2010 at the read naming the member, in the app as in a referenced project, where it built and called a member nothing defines, while `new Ledger().Total` and `Ledger.Open().Total` stay one site each, told where the type is named

#### Scenario: A position written as nothing

- **WHEN** a page declares a field `Ledger? _ledger`, a method taking `Ledger? ledger`, a `List<Ledger>` and its `FirstOrDefault()`, a cast `(Ledger)o`, or shows `nameof(Ledger)`
- **THEN** the build succeeds, and the page's module names no `Ledger`

#### Scenario: Server code names it freely

- **WHEN** a page's Server Action body or `[ServerOnly]` member, a `[ServerOnly]` method of a class that crosses, or another `[ServerOnly]` class names `Vault` and `Ledger`
- **THEN** the build succeeds, and no module names either

#### Scenario: A component marked server-only

- **WHEN** a page places `new Badge()`, a top-level component marked `[ServerOnly]`
- **THEN** the build succeeds, writes `Badge`'s module, and the page imports it

#### Scenario: A base list's type argument

- **WHEN** a page is declared `Home : StatelessComponent, IMark<Ledger>` or `Home : Shell<Ledger>` over a generic base component, or shows a class declared `LedgerHolder : Holder<Ledger>`, in the app or from a referenced project
- **THEN** the build succeeds, and no module names `Ledger`

#### Scenario: A dictionary a Server Action takes, and a string that names the type

- **WHEN** a page's `[ServerAction]` takes a `Dictionary<string, Ledger>`, or a record that crosses holds the literal `"Ledger"`
- **THEN** the build succeeds, the page's module names no `Ledger`, and the record's holds the literal and imports nothing of `Ledger`

#### Scenario: A constant of it, outside a component

- **WHEN** a class, a record, a struct or a static class, in the app or in a referenced project, reads `Vault.Most` of a
  `[ServerOnly]` class that declares `public const int Most = 50;`, in a body, a field, a parameter's default or a case
- **THEN** the build succeeds, its module holds `50` and names no `Vault`, as a page's does

#### Scenario: A value of it whose module says no name

- **WHEN** a page, a class, a record, a struct or a static class throws `new Coded(42)` of a `[ServerOnly]` exception, catches
  it, tests `o is Coded` or filters `OfType<Coded>()`, writes `Ledgers l = [1, 2]` over a `[ServerOnly] class Ledgers : List<int>`,
  reads or writes `bag[0]` of a `[ServerOnly]` indexer, matches it with `[1, ..]`, copies a `[ServerOnly]` record with `with`,
  splits it by position, or interpolates a `[ServerOnly]` value
- **THEN** each fails the build with one EQ2010 where it is written, where a page, a record and a struct built, and the browser
  threw an exception with none of its class's members, or called a member nothing defines
