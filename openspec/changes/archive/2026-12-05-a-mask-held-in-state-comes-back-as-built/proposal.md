## Why

Closes #2073, a Bug under #2069. The dashboard's kept mask (`KeptMask`, from #1938) read "Changed on the way" in
Chromium on every run, on main at 70558d367 too: a `RadialOpacityGradient` held in a page's state came back with its
stops' offsets as the doubles of the wire's text, 0.35 where C# holds the single 0.35f, so `Stops[0].Offset == 0.35f`
answered false in the browser and true on the server.

A get-only member crosses as data when the widest constructor is handed it, the match System.Text.Json makes.
`OpacityGradient.Stops` (`=> _stops`) was matched to `OpacityGradient`'s own constructor, which is
`private protected`. An app's build hands eqc the vocabulary's REFERENCE assembly (`obj/ref`), which keeps only what
another assembly may reach: that constructor is not in it, so eqc left the stops out of the hydration spec. The
compiler's tests compiled against the implementation assembly, where the constructor is, and never met it.

## What Changes

- A get-only member is matched to the widest constructor of the type being BUILT, inherited members included, as
  System.Text.Json matches it, or of the type that declares it, counting only the constructors every build sees: all
  of a type in source, the public ones of a type read from metadata. `RadialOpacityGradient`'s and
  `LinearOpacityGradient`'s own constructors are handed the stops, and what eqc reads from a reference assembly and
  from an implementation is the same.
- `OpacityGradient`'s own constructor is `private protected`, so the entry of the closed hierarchy's base holds only
  what it stores; each kind's entry carries its stops, and the browser rebuilds a mask as its kind. An abstract record
  of the app's own source still crosses with what it hands its protected constructor.

Nothing an app writes changes.

## Capabilities

### Modified Capabilities

- `hydration-contract`: a vocabulary value crosses with what it was built with as an app's build reads the
  vocabulary, from its reference assembly.

## Impact

- `AValueCrossesAsItsReferenceAssemblyDescribesItTests` describes every concrete public type of the vocabulary from
  its reference assembly and from its implementation, and holds the two alike. On main it names
  `LinearOpacityGradient`, `OpacityMask` and `RadialOpacityGradient`.
- The dashboard's kept-mask e2e (`tests/e2e/tests/azulejo.spec.ts`) passes in Chromium, where it failed on main.
