- **2026-12-16 · A number set on a transpiled size holds the size .NET holds**: `SizeValue`'s and `TileLength`'s
  conversions from a number pass the number through, because the vocabulary's hand-written twins normalize it. Code eqc
  writes normalizes nothing: `Card.Width` held the bare number, and so did a local, a parameter, a returned value, an
  array element, a cast and a `foreach` variable in a page, whose `Kind` read nothing in the browser where .NET read
  `Fixed`. eqc now calls the conversion, `SizeValue.fromFloat`, wherever the value does not land in a member or a
  parameter of a type whose twin is written by hand, and a number handed straight to a node twin still crosses as the
  number it is. The conformance harness references the component library on both sides, as the SDK hands it to every
  app. `ASizeFromANumberConformanceTests` holds it, failing with main's eqc and with every runtime type passing it
  through. [#2425](https://github.com/eQuantic/equantic-ui/issues/2425)
