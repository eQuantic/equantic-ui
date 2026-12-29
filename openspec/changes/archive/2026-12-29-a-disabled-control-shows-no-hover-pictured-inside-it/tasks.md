# Tasks

- [x] 1.1 `ControlStates.Of` asks for the disabled control before the hover. Proof: `ControlNodeNativeTests.AStatePicturedInADisabledControl_IsNotShown`, whose hover case fails without it.
- [x] 1.2 `WebLoweringVisitor` lays no hover pictured in a disabled control over `Scrolled`, and leaves it no member of `Collapsed`. Proof: a case in `HeaderScrolledRealizerTests` and one in `ACollapsedLookRealizerTests`.
- [x] 1.3 `lowerBox` the same. Proof: a case in `header-scrolled.spec.ts` and one in `header-collapsed.spec.ts`.
- [x] 2.1 `control-states.spec.ts` makes a declared glide last a minute from before the change until it is read. Proof: with half a second between the change and the read the old cases fail and these pass, and they fail when the element declares no glide.
