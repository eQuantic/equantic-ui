# Tasks

## 1. The compiler

- [x] 1.1 A pattern names each member it reads, and the operation settles the names once it is written: read in place where it
      is mentioned once, held where it is mentioned more
- [x] 1.2 A member an override or an implementation may answer for is asked for once whoever declares it
- [x] 1.3 The conformance suite runs each case of the issue on both sides, in TypeScript and in plain JavaScript, and the
      transpiled components change only where a pattern held a member it mentions once

## 2. The runtime

- [x] 2.1 `count` reads the count once
- [x] 2.2 `collectionCount` reads the count of an `ICollection<T>` alone, once, an empty one's included
- [x] 2.3 The conformance suite runs each case on both sides, and the runtime's own tests count the reads

## 3. Proof

- [x] 3.1 Every test fails without the fix, and with the most plausible wrong ones: a scan of the build's classes for one that
      answers, every member held wherever it is mentioned, and a member of a member counted only where the text names it

## 4. Documentation

- [x] 4.1 The wiki's Supported Features page in its five languages
- [x] 4.2 The ledger's entry
- [x] 4.3 The company site searched for what the change alters
