- **2026-12-22 · The modules of a build are bound in one compilation, the build's own**: eqc read each file again to
  write its module, and the new tree took the place of the one the build's compilation held, which makes another
  compilation. Every answer kept by compilation or by symbol was then found again for each module, and a cold build of an
  app that reaches 310 types of a package took ten seconds of which six asked whether a function reaches itself. A module
  is written from the build's own tree now, and a text the build does not hold, an editor's buffer, is bound as it was.
  `samples/SharedLibrary` takes 12.9 seconds of processor time where it took 19.9, and both web samples are written the
  same, file by file. A build counts the compilations it made beside its own, and the tests hold it to none
  ([#2729](https://github.com/eQuantic/equantic-ui/issues/2729)).
