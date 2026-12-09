# Proposal

Closes #2133, a bug under #898 (1.0: the web SDK stable, with the native track experimental).

## Why

Both web producers name a declaration's atomic class `eq-` and the declaration's FNV-1a hash in base 36,
and name an adaptive gate `eq-v`, its kind (`c`, `m` or `x`) and its threshold. The two namespaces
overlapped: `height:38px` hashes to `vc191n`, so its class was `eq-vc191n`.

The browser's runtime tells a gate by its name, and read any name that started `eq-v` and a kind as one,
with a threshold of `NaN` when the rest was no number. So:

- a `Pressable` whose child carried the class was taken for one whose child draws no box (a gate is
  `display: contents`), and the runtime marked the boxes under it `eq-lift`, which the server, deciding
  by structure, did not write: the page failed to hydrate as served. francine-bolos/francinebolos-web#440
  met it as a 38 dp chevron button, and every page of a back office failed `HydrationAssert`;
- the focus trap asked whether such a "gate" was open, and a middle or expanded one, whose `NaN` media
  matches no width, counted the element as hidden.

On the server, gates and declarations share the sink's rules by name, so a hash equal to a whole gate's
name (`vc600` is one base 36 can spell) would have kept one of the two rules and dropped the other.

## What Changes

- **A declaration's class is never named in the gates' namespace.** Both producers mint an atomic class
  in one place, `StyleAtomizer.AtomicClass` and its twin `atomicClass`: `eq-` and the hash, and a hash
  that starts `v` and `c`, `m` or `x` after an underscore (`eq-_vc191n`). Base 36 never spells an
  underscore, so the escaped name is no other declaration's either. Every other class keeps its name.
- **The browser reads a class as a gate only when it is a gate's name.** `gateCondition` accepts a name
  only as `gateCompactUntil`, `gateMediumFrom` and `gateExpandedFrom` spell one: a kind, a threshold spelled
  back exactly as the writers spell it, and a second threshold for a middle range alone. Anything else
  has no rules, hides nothing and is no box-less wrapper.

For a developer using the SDK nothing they write changes: a page whose style happened to hash into the
gates' names hydrates as it was served, and an element inside such a box stays on the screen and in a
focus trap's reach.

## Parts reached

The web realizer (`StyleAtomizer`, `StyleSink`) and the runtime (`style-atomizer.ts`). Neither the public
surface nor the developer surface moves: `AtomicClass` is internal and `atomicClass` is the runtime's own.
The shared atomizer fixture gains `height:38px`, pinned by both suites. No break.

## Principles

- **9, the structural fix and the instrument that fails.** The namespaces are made disjoint where names
  are minted, on both producers, rather than a reader guessing harder; the strict reader stays because a
  name it cannot read must answer nothing. The shared fixture pins the escaped name, so a twin that drifts
  fails its suite.
- **4, written once and realized per target.** The server and the browser mint the same name from the same
  declaration, byte for byte, and the runtime reads a gate's name with the grammar the writers write.
- **14, a gap is reported, never worked around.** The app that met it worked around it by changing a
  height; the fix is here.
