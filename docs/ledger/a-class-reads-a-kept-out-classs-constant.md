- **2026-12-27 · A class's module says what C# says of a constant and of a store**: a class, a record or a static class
  that read `Vault.Most` of a `[ServerOnly]` class was refused with EQ2010, though its module held the value and named no
  `Vault`, as a page's does. The net under the fences asked whether each name its syntax holds stays on the server, before
  asking whether the module names it ([#3026](https://github.com/eQuantic/equantic-ui/issues/3026)). And a property whose
  getter answers for a null `field` keeps a store C# takes a null into with no warning, which the twin declared without
  the null, so the runtime's `tsc` refused the write and `SheetValue` wrote `null!` for it. The store is declared as C#'s
  own flow analysis says the field is ([#3028](https://github.com/eQuantic/equantic-ui/issues/3028)).
