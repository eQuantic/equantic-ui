- **2026-11-30 · A write on record is one the module makes, so a base's import is decided by its writes**: the record
  of the twins a module writes (#830) counted writes the module never made, which kept their names on the walk.
  A property's type was recorded where its getter or the compiler's accessors would be written, an auto-property's
  included, which has none; and an `out var`'s type was recorded while its declaration was decided, though two
  declarations of one name with different types are written `any`. Both record what is written now. The baseline of
  imports decided by the walk shrinks from three lines to none (`EmittedFlex: EmittedShape`, `EmittedFramed:
  EmittedShape`, `EmittedScopes: EmittedPointer`), and #1897's `FocusScopeNode: FocusNode` needs none
  ([#2040](https://github.com/eQuantic/equantic-ui/issues/2040)).
