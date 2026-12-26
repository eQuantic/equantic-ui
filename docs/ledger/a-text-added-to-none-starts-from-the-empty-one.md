- **2026-12-22 · A text added to a target that holds none starts from the empty text**: a Bug under #2498
  ([#2665](https://github.com/eQuantic/equantic-ui/issues/2665)), found while #2651 was being fixed. The value a `+=`
  adds was converted as C# converts it and the target crossed as it was, so `s += "a"` over a null text left `nulla`,
  and `n += 1` the number 1. A target that may be null is written from the empty text now, `s = (s ?? '') + 'a'`,
  whatever it is, a member behind `?.` and an `object` included, by the rule a `+` already followed. An array's
  element is one of them whatever its type is annotated, since `new string[2]` holds two nulls, and a `+` or a hole
  reads it so too. C#'s flow analysis is believed only where nothing else can write the text, nor replace the object
  it is read off: it forgets nothing at a call, so `_log = "x"; Clear(); _log += "a"` was `nulla` too, and `_p.Nick`
  of a record `_p` no longer held. A target in a tuple, in parentheses or behind `?.` runs its path once. A target
  known to hold a text keeps `s += 'a'`. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
