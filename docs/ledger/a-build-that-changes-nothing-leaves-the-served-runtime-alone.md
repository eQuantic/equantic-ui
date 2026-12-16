- **2026-12-15 · A build that changes nothing leaves the served runtime's files as they were**: eqc's `runtime-set`
  emptied the Server's `wwwroot/runtime` and wrote every file again, on every build of the Server, hot reload's start
  included, since its compiler asks MSBuild for eqc's arguments. The bytes were the same but for the bundler's
  metafile, yet each of the 622 files was deleted and created again, and dotnet watch, watching the Server's project in
  the source tree, read files deleted and added, reloaded the projects, and hot reload degraded after it: pages
  mounted, eqc loaded cold. The set is built whole in the scratch folder now and written into the served one file by
  file, a file of the same bytes left as it was, and the metafile is written with its members in order, so the same
  set writes the same metafile. `RuntimeSetIsWrittenInPlaceTests` builds the set twice into one folder, and holds the
  served metafile to what bun wrote, with every object's members in order of their names.
  [#2416](https://github.com/eQuantic/equantic-ui/issues/2416)
