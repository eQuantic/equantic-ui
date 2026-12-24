## MODIFIED Requirements

### Requirement: A package's type has no name in the browser

A static member of a type of an assembly the build has no source for, a package's, of any kind of type,
an interface's included, and whatever its name, `Count` included, read qualified, through an alias named
like any other type, read or called through `using static`, called qualified, or taken as a method group, and a construction of
such a type, SHALL fail the build with EQ2004 naming the member or the type and the assembly it comes
from, and what is read or called from one SHALL be refused with it, told once at its root. A value of
such a type SHALL keep reading its members by name, as the data the server sends, a type test of a value held as the type
already SHALL ask whether it is null, and a constant and an
enum's member SHALL be their values. A type test that narrows to such a type SHALL be refused with EQ2004, except to an enum
of the SDK's own, which the browser holds in a box that names it. The SDK's own packages SHALL be asked as any other is: a type of one
is the runtime's when its assembly is one the runtime carries or when the type says the runtime provides
it, never because of the assembly's name.

#### Scenario: A static through an alias named like a platform type

- **WHEN** a page reads `Int32.MaxValue` under `using Int32 = Vendor.Status`, `DateTimeOffset.Now` under
  `using DateTimeOffset = Vendor.DateTime`, or `String.Empty` under `using String = Vendor.Status`
- **THEN** the build fails with EQ2004 naming the package's member and `Vendor`, where a strategy that
  claims the platform type by its spelling wrote its member: `Int32.MaxValue` was 2147483647

#### Scenario: A static read of a package's class

- **WHEN** a page of an app that references the package `Vendor` writes `Text(Status.Label, …)`, where
  `Vendor.Status` is a class of that package
- **THEN** the build fails with EQ2004 naming `Vendor.Status.Label` and `Vendor`, and writes no module
  naming `Status`

#### Scenario: An eQuantic package the SDK does not ship

- **WHEN** a page reads `Clock.Zone`, calls `Clock.Now()` or constructs `new Clock("a")`, where
  `eQuantic.Core.Timing.Clock` is a class of the package `eQuantic.Core`
- **THEN** the build fails with EQ2004 naming the member and `eQuantic.Core`: the SDK ships twins of its
  own assemblies and of what the runtime provides, never of a namespace that merely starts like its
  own

#### Scenario: A construction of a package's class

- **WHEN** a page writes `new Gauge("a").Name`, `new Money(1m, "EUR")` or a target-typed `new("t")` of
  `Vendor.Gauge`
- **THEN** the build fails with EQ2004 naming the type and `Vendor`

#### Scenario: A chain from a package's static or construction

- **WHEN** a page writes `Status.Make().GetType().Name`, `Status.Culture().Name` or
  `new Gauge("a").GetType().Name`, where `Status.Culture()` answers a `CultureInfo`
- **THEN** the build fails with one EQ2004, naming `Vendor.Status.Make`, `Vendor.Status.Culture` or
  `Vendor.Gauge` and `Vendor`, where `object.GetType` and `CultureInfo.Name` were told again

#### Scenario: What names no class

- **WHEN** a page reads `Status.Answer`, a constant, `Level.High`, an enum's member, or `nameof(Gauge)`
- **THEN** the build succeeds and the module holds their values

#### Scenario: A package of the SDK's the runtime has nothing of

- **WHEN** a page constructs `new Player("a")`, reads `Player.Version`, tests `o is Player` or calls the
  extension `node.Played()`, where they are of the package `eQuantic.UI.Something`, which carries no
  sources and declares no twin
- **THEN** the build fails with EQ2004 naming the member or the type and `eQuantic.UI.Something`, where
  the page built and its module named a class nothing defines

#### Scenario: A class of the app's over a package's

- **WHEN** a page is declared `class Mine : Player`, where `Player` is of the package `eQuantic.UI.Something`
- **THEN** the build fails with EQ2004 at the base list, naming `Player` and the package, where the module extended a class
  nothing defines
- **AND** marked `[ServerOnly]` it builds and has no module, and a page that constructs it fails with EQ2010

#### Scenario: A type test the browser can answer

- **WHEN** a page tests `o is Display d` over an `object` that may hold `Display.Grid`, a text or null, `upload is StoredUpload u` over
  a `StoredUpload?`, or `o is HtmlStyle`, `o is DynamicElement`, `o is HtmlElement` or `o is ClassBuilder` over an `object`
- **THEN** each answers what .NET answers

#### Scenario: A type test the browser cannot answer

- **WHEN** a page tests `o is HtmlNode`, `o is RenderContext` or `o is StoredUpload` over an `object`
- **THEN** the build fails with EQ2004 naming the type, where the first two were true for any value

#### Scenario: An element that draws its children

- **WHEN** a class over `HtmlElement` answers a node whose children are `Children.Select(child => child.Render())`
- **THEN** the build succeeds, and the browser's element answers the nodes .NET's does

#### Scenario: A type the runtime has the shape of alone

- **WHEN** a Server Action answers an `HtmlNode`, a record holds one, a page constructs one by its target's type,
  `HtmlNode node = new() { Tag = "li" }`, or hands `HtmlNode.Text` over as a delegate
- **THEN** each is the plain object the runtime reads, and no module names `HtmlNode` or `RenderContext` as a value, which
  the runtime exports neither of

#### Scenario: A web type the runtime has

- **WHEN** a page constructs a `DynamicElement`, an `HtmlStyle` or a class that derives from `HtmlElement`,
  reads `HtmlNode.Text("a")`, or writes `ClassBuilder.Create().Add("a").Build()`
- **THEN** the build succeeds, and each is the runtime's

#### Scenario: Every class an app can see

- **WHEN** a page's code names any public class or struct of any contract assembly that packs no sources
- **THEN** the runtime's set exports it, or the build refuses the line that names it

## ADDED Requirements

### Requirement: The class builder's functions are the runtime's

`ClassBuilderExtensions.JoinClasses` and `ClassBuilderExtensions.WhenClass` SHALL be written as the runtime's
functions of the same name, each argument in its parameter's place and an array handed whole to the classes
spread, with a `!` as without one. A null array handed to `ClassBuilder.When` SHALL add nothing where the condition does not
hold, as in .NET.

#### Scenario: Classes joined in a page

- **WHEN** a page writes `ClassBuilderExtensions.JoinClasses("a", "b")` or hands it one array
- **THEN** the module calls `$eq.css.joinClasses` with each class, where it called a member of
  `$eq.css.classBuilderExtensions`, which the runtime does not have

#### Scenario: Classes that may be none

- **WHEN** a page writes `ClassBuilder.Create("a").When(extra is not null, extra).Build()` and `extra` is null
- **THEN** it answers `a`
