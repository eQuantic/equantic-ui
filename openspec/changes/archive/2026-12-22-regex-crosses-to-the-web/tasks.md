## 1. The runtime's twin

- [x] 1.1 The translator: .NET's grammar to a `RegExp` source, the group map, the refusals
- [x] 1.2 `Regex`, `Match`, `Group`, `MatchCollection`, `GroupCollection`, the statics and the replacement
- [x] 1.3 Specs over the translator's rules, and the runtime type-checks and passes
- [x] 1.4 The twin is an entry of the runtime's set of its own (`standalone-modules.ts`), and the core never reaches it

## 2. eqc

- [x] 2.1 `RegexStrategy`: the constructors, the statics, the members and the indexers
- [x] 2.2 The BCL audit probes the five types, the out-of-scope members keep a diagnostic

## 3. Proof

- [x] 3.1 The conformance suite runs the measured cases and seeded patterns over seeded texts on both sides,
  comparing every match, group and replacement
- [x] 3.2 Every construct inside every other, and every class under every option, compared on both sides
- [x] 3.3 Seeded malformed patterns on both sides, comparing what is taken and each error with its offset
- [x] 3.4 A page of the hydration site draws what patterns answer as the server drew it, and alone fetches `regex.js`

## 4. Documentation

- [x] 4.1 The wiki page of the supported .NET surface in its five languages, and a ledger entry citing #1131
- [x] 4.2 The change archived before the merge
