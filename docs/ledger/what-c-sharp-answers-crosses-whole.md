- **2026-12-26 · Four shapes of ordinary C# that answered another value**: `var b = a; b.Next;` changed `a` where `Next` is a
  getter that writes its struct, since the value was copied before a method that writes it and before nothing else
  ([#2963](https://github.com/eQuantic/equantic-ui/issues/2963)). A getter, an indexer's accessor and an event's are that kind of
  member too, and the rows written for them found two rules that had been read off the documentation and not off .NET: a
  method that writes a `foreach` or a `using` variable writes the variable itself, two calls counting to two, where the twin
  ran each on a copy, and one behind `?.` over a nullable runs on a copy, where the twin wrote the nullable. A struct's method
  that writes its own variable by the variable's name lost one of the two writes
  ([#2962](https://github.com/eQuantic/equantic-ui/issues/2962)): the write by the name gave the variable a copy, and the method
  went on with the object it had. The place is asked when it runs whether it holds that object. What code outside the struct
  writes there meanwhile is still lost, which only a variable that is a reference could answer. `Sum` threw with a selector that
  declares a variable, the one operator written inline that had nowhere to declare it
  ([#2959](https://github.com/eQuantic/equantic-ui/issues/2959)), and a component's partial method was in no twin when its
  defining half came first, because the parser kept the first declaration of a name and that one has no body
  ([#2969](https://github.com/eQuantic/equantic-ui/issues/2969)).
