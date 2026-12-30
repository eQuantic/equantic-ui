- **2026-12-25 · A vocabulary value has its zero and its text in the browser** (#2837, #2838): `default(TypeStyle).Size`
  threw in a page, `new Transform2D().ScaleX` was 1 where .NET answers 0, and `new Point(1, 2.5f)` in a string was
  `[object Object]`. Every struct of the vocabulary a page may hold carries its zero on its twin, which `default`, an array's
  elements, an unset field and `new T()` all take, so `[ZeroConstructs]`, which fifteen structs carried and the rest did
  not, is gone. Every record writes the text the C# compiler writes for it, the members it derives and a `[Flags]` enum's
  names among them, from its twin's own members and a generated module that says only what those do not, and the browser's
  network, location and motion services hand over those twins, where they handed plain objects. A test over the
  vocabulary executes the zero of each struct and the text of each record on both sides, so the next type without one fails
  by name.
