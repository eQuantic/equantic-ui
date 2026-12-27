# Proposal

Closes #2070, a Bug.

## Why

A component's constructor takes its services as interfaces, so the build read every interface outside `System` as one.
It is right for an app's `IClock clock` and wrong for a rule an author hands over: `ITextInputFormatter` left the twin's
constructor, the site that built the field dropped the argument, and the generated factory never offered it. On the web
a field built with a mask had none, with no error anywhere. `TextInput` and `FormInput` went around it with an init
property, and a component of an app's own had no way around it at all.

## Prior art

- **Flutter** has no such question: a widget takes values through its constructor and services from the tree
  (`InheritedWidget`), so the two never share a list of parameters.
- **Blazor** marks the service: a property is injected where it carries `[Inject]`, and everything else is a parameter.
- **.NET MAUI** hands a page's constructor to the container, and a control's to its author.

Here a component's constructor carries both, as .NET's own dependency injection does, and services are the common case
by far. So the exception is what says so, and it says so once, on the interface, rather than on every parameter.

## What Changes

- **`[NotAService]`**, on an interface: it is a value whoever draws the component passes. The parser, the construction
  site, a base's constructor and the factory generator read it from one rule. An app marks an interface of its own the
  same way.
- **The container is a page's caller.** eqc writes on a page's twin how the container builds it, a static the browser's
  router calls, with what the app registers for each marked interface it takes. The constructor stays what the author
  wrote, so a component that draws the page passes it one. A page routed by `MapPage<T>` carries no attribute, and the
  build reads the route from the same `Program.cs` it reads the registrations from.
- **Every interface of the contract says which it is.** 36 are marked, and a test fails on one that no host registers
  and that does not say so, or that says so while a host registers it.
- **`TextInput` and `FormInput` take `formatter`** in their constructors, as `TextInput`'s factory did. **BREAKING**: the
  property is read-only.
- **EQ2116** names the mark where a component that is no page needs an interface nobody registers.
- **BREAKING**: a component that took one of the 36 from the container is handed it by whoever draws it, on the server
  and on Photon as in the browser. A required parameter stops compiling at the factory's call, and one with a default
  is that default.

## Impact

- `CapabilityRule` and its readers in eqc and in the generators, `eQuantic.UI.Primitives`, `eQuantic.UI.Components`,
  and the browser's router
- `openspec/specs/component-factories`
- The wiki's Capabilities in the five languages, and Upgrading
