# Proposal

Closes #2868 and #3041, sub-issues of #2901 (known defects before 1.0).

## Why

A component takes its services through its constructor, as interfaces. In the browser its twin asked the container for each one
whatever its caller wrote, so the call dropped the argument that stood in a service's place:

- a service the caller made was gone. `new Row(new Five(), "a")` drew with `Five` on the server, and in the browser with the one the
  app registers, or with none (#2868);
- a component handed `null`, or left with the `null` its parameter defaults to, drew on the server without the service and in the
  browser with the registered one (#3041).

No word was said of either. In .NET a constructor's caller decides what it is handed, and the container is only the caller of what it
builds.

## What Changes

- The twin's constructor takes a service in the place C# gives it, and asks the container only where it is handed `undefined`, which
  no C# call hands: the router's page, and the component the generated factory builds.
- A construction passes every argument in its place, and `null` for a service it leaves out, or that is missing when it runs.
- A component hands its base what C# hands it: the service of its `: base(…)` or of its base clause, and `null` for one left out,
  with no call written at all included. A component with members to set and no constructor of its own writes that call too: it forwarded
  the object that sets them, which its base took for its first argument.
- A layout says how it is built around the page where a wider constructor of it takes a service: the browser hands a layout the page
  alone, and the twin's first place may be the service's now.
- A parameter whose type is a type parameter is a value whatever closes it: `new Cell<IShape>(circle)` over `Cell<T>(T item)` read
  the interface as a service and dropped it.

A service a component cannot work without, and that nobody registers, still fails the build with EQ2116.

## Impact

- eqc: `ServicePlaces`, the one layout of a component's arguments, `ObjectCreationStrategy`, `TypeScriptEmitter`, `CapabilityRule`.
  The runtime: `LayoutHost`, which asks the layout's twin. No public API.
- `openspec/specs/app-services`.
- A page that built a component with `null` for a service, and drew right in the browser because the container's was used, now draws
  there what the server drew. The wiki's Upgrading says so.
