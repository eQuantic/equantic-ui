- **2026-12-26 · Four shapes of ordinary C# that answered another value**: a struct's method that writes its own variable by the
  variable's name lost one of the two writes ([#2962](https://github.com/eQuantic/equantic-ui/issues/2962)): the write by the
  name gave the variable a copy, and the method went on with the object it had. The place is asked when it runs whether it holds
  that object. What code outside the struct reads there meanwhile and keeps is a copy, and only of a variable a member names:
  asked of the whole type, the rule cloned a generic container's value that nobody had assigned, which is null in the
  browser, and threw. What that code writes there is still lost, which only a variable that is a reference could answer. A
  pattern that runs a getter or a `Deconstruct` that writes its struct changed the value it reached
  ([#2963](https://github.com/eQuantic/equantic-ui/issues/2963), whose other half came with #3017). The rows written for it,
  each measured in .NET, found a rule nobody had written down: the C# compiler tests a local or a parameter where it is, so
  such a member writes it, and copies anything else once for the whole operation, `this` and a parameter the instance keeps
  among them. `Sum` threw with a selector that declares a
  variable, the one operator written inline that had nowhere to declare it
  ([#2959](https://github.com/eQuantic/equantic-ui/issues/2959)), and a component's partial method was in no twin when its
  defining half came first, because the parser kept the first declaration of a name and that one has no body
  ([#2969](https://github.com/eQuantic/equantic-ui/issues/2969)). The review found two more places that read the defining half:
  `+=` on a partial event wrote a field nothing reads, and an extension's defaults were lost when it was called on its
  receiver.
