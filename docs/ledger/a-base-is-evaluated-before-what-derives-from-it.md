- **2026-12-27 · A page may name a base before what derives from it**: a Bug under #2901
  ([#2915](https://github.com/eQuantic/equantic-ui/issues/2915)). A base whose own code makes a class that extends it, as
  a `Default` or a factory method does, has a module that imports that class's, which imports the base's. A page that named the
  base alone had the derived class evaluated before there was a base, and did not load. The build finds the modules that import
  each other and hold a class with its base, and writes them so that every way in evaluates the bases first, as Dart's web build
  groups its libraries by their cycles. Each class keeps a file and a map of its own, every other module is the file it was, and
  a page downloads nothing it did not. The designer's preview, which is one script, had the same order wrong and takes the same
  rule.
