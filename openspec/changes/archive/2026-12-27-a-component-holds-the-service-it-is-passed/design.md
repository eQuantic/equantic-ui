# Design

## Refuse the argument, or pass it

The issue asked for a diagnostic at the construction site: an argument that is not `null` in a service's place fails the build. That
was built first, and it cost more than it gave. To refuse only what the browser loses, the build has to know where a value came from
(a local, a member, a fallback behind the container's own, a branch), it cannot always tell, and every answer it gives is a `no` to
code .NET runs. Passing the argument needs none of it, and answers #3041 with the same rule.

## Prior art

- **.NET**: `ActivatorUtilities.CreateInstance` fills from the container what its caller does not pass, and uses what it does.
  A `new` never asks the container.
- **Flutter** hands a widget its dependencies through the constructor, or finds them with an `InheritedWidget`: what the parent
  writes in the constructor is what the widget has.
- **Blazor** keeps services out of the parameters (`[Inject]`), so a parent cannot pass one, and says so by the shape of the code.
  A component here takes them as constructor parameters, as .NET's classes do, so a parent can.

## What says "nobody handed one"

`undefined`. C# has no such value, so no translated argument may be it: an argument that can be undefined when it runs, a field never
assigned or a dictionary that has no such key, is passed as `value ?? null`. The two callers that hand nothing are the SDK's: the
router builds a page with no argument, and the generated factory's `CapabilityScope.Require<T>()` or `Resolve<T>()`, which is how a
host answers on the server, is passed as `undefined`.

An `HtmlElement`'s twin has kept every parameter in its signature since #1837. A component's now reads the same way.

## A constructor that is not the twin's

A component's twin has one constructor, its widest, whichever C# calls (#2897). A call of a narrower one is laid over the widest's
places: a service goes to the one of its name and type, the rest fill the values in order. A service the called constructor does
not take is one the component never had in .NET, so it is `null`, unless that constructor chains to another one with `: this(…)`: what it
chains with is not read here, so the container is asked, as it was.

`LayoutHost` is the one caller of the runtime's own that hands a value by place: `new Layout(page)`. Reading the twin's constructor in the
browser to find where the page goes is a guess about names, so the twin says it, `static $aroundPage(page)`, and only where its
constructor takes a service. The host asks the class it was handed and not its base, whose answer builds another layout.
