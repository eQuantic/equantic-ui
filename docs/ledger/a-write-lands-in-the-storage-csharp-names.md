- **2026-12-24 · A write lands in the storage C# names** (#2846, #2857, #2886): the browser gives a struct or a tuple its
  copy when it is written, and named the storage again to do it. `a[i++].Name ??= "y"` read one element and wrote another,
  `d.Dots[d.Next()].X = 9` changed every other name that held the struct, and `t[0].A += V()` was lost where `V` wrote
  `t[0]`. What names the storage is evaluated once now, and the copy is made once the value ran. A write past an array's
  end throws, as .NET's does, where it grew the array, and a write behind `?.` is the plain one, so a list's checks its
  position and stops a `foreach` over it. A method that writes its own struct, or a getter, runs on a copy of anything
  that is no storage: a choice, a `switch`, a `??`, an assignment, an unboxing, a nullable behind `?.`, where a list of
  the receivers met so far decided it. An iterator and an async method of a struct start from a copy of it.
