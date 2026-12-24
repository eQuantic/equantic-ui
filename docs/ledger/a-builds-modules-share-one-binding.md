- **2026-12-24 · An app's build compiles the app, once, in one compilation**: eqc read each file again to write its
  module, and the new tree took the place of the one the build's compilation held, which makes another compilation. Every
  answer kept by compilation or by symbol was then found again for each module, and a cold build of an app that reaches
  310 types of a package took ten seconds of which six asked whether a function reaches itself. A module is written from
  the build's own tree now ([#2729](https://github.com/eQuantic/equantic-ui/issues/2729)). The SDK also handed eqc the
  sources of the components, the charts and the spreadsheets, 129 files the runtime already carries, and all a build kept
  of them was the SDK's own strings. Those are handed as the `.resx` files they are, the three packages ship no source,
  and `samples/SharedLibrary` compiles its own files where it compiled 134. An app may give a component of its own the
  name of one of the library's, which failed its build with EQ1005
  ([#2758](https://github.com/eQuantic/equantic-ui/issues/2758)). What a build serves for the samples is the same byte for
  byte, and a build counts the compilations it made for one file alone, which the tests hold to none.
