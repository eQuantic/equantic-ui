- **2026-11-30 · A primary constructor's parameter a method reads in a local's initializer is held**: eqc reads
  which parameters a class's instances hold from the members that read them outside an initializer, and it skipped
  every initializer under a member, a method's locals included. A parameter read only there was taken for the
  constructor's, the twin never stored it, and #1556's masonry sample laid out every column at a width of `NaN` in the
  browser. Only a property's own initializer is skipped now. Three conformance cases diverge from .NET on main and
  answer as .NET does with the fix ([#2033](https://github.com/eQuantic/equantic-ui/issues/2033)).
