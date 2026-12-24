- **2026-12-24 · A local function and an operator that yield answer their sequence** (#2884): each was written as a function
  with a `yield` in it, which is no JavaScript outside a generator, so the module that held one did not load and the build
  said nothing. One place lowers a function's block now, and the block says whether it yields, where each emitter said it
  before. An endless one is refused with EQ2005 there too. An async iterator is still a promise its loop refuses (#2889).
