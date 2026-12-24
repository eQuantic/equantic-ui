# Tasks

## 1. The fix

- [x] 1.1 The runtime's class, its two factories, and its specs
- [x] 1.2 Creation by sizes and by values, of any rank, and an element as a `Place`
- [x] 1.3 Its members, `foreach`, LINQ, a spread and `Array.Clear`
- [x] 1.4 EQ2004 for the other statics of `Array` over one, and for a type test of one over a value not held as such
- [x] 1.5 The wire: the server's converter, and the hydration spec that rebuilds one in the browser
- [x] 1.6 What a call by reference takes before it runs, in C#'s order (#2672)
- [x] 1.7 `Array.Clear` and `Array.Resize` through the runtime (#2666, #2693)
- [x] 1.8 What the first review found: a delegate read before the arguments, a `!` on a place, an item of a tuple, a value's
  field given another array, and an array of rectangular ones searched

## 2. Proof

- [x] 2.1 Each use runs as .NET runs it, with and without annotations (`RectangularArrayConformanceTests`)
- [x] 2.2 Each refusal names what it refuses (`RectangularArrayTests`)
- [x] 2.3 A page's field reaches the browser's first build, and a Server Action takes one and answers one
- [x] 2.4 Each call by reference, each clear and each resize runs as .NET runs it (`ByReferenceArgumentConformanceTests`, `ArrayClearAndResizeConformanceTests`)
- [x] 2.5 The tests fail on main's compiler, and on one that builds a default once for every element, reads LINQ of one as an array, checks the flat position alone and holds a place without what is written before it
- [x] 2.6 The whole suites, and the emission pins

## 3. Documentation

- [x] 3.1 `docs/DIAGNOSTICS.md`, EQ2004
- [x] 3.2 The wiki's Supported Features, in its five languages, and Upgrading in English and Portuguese
- [x] 3.3 The ledger entry, under `docs/ledger/`
