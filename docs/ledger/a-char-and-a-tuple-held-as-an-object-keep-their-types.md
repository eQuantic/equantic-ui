- **2026-12-27 · A char and a tuple held as an `object` keep their types** (#3169): the browser holds a char as a text of one character, so `(object)'a'` equalled
  `"a"`, was a `string` to a type test, was found under it in a dictionary and ordered as a text, and `Convert.ToInt32` parsed it. Inside a tuple held as an
  `object` nothing was boxed, so a member compared by the name of its key and `o is (int, char)` was true of any value. A char goes into the box a member and a
  float went into (#552, #2499), a tuple and a pair box the items that need one, and what reads a box asks its type: `Equals`, a hash, a key of a set and of a
  dictionary, `Distinct`, an order, a type test, a pattern, `OfType`, a cast and `Convert`. A char boxed only to be written takes no box, and a cast to `string` asks whether
  the value is a text. A value boxed through a type parameter is still the plain one (#755), and so is what a server sends inside an `object` member (#3165). An
  `object` that reaches a `dynamic` leaves its box on the way, but where a type alone takes it there (#3410).
