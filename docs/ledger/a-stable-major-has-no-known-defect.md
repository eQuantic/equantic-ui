- **2026-12-23 · A stable major goes out with no known defect on what it promises**: the maintainer decided that 1.0's
  quality comes before its date, and 88 open bugs of the web and the compiler sat outside its milestone, where nothing
  would have said so on the day of the tag. They are in it now, and every open Bug holds the tag of a stable major,
  whatever its milestone, until it is fixed or the owner accepts it in writing. The labels `native`, `tooling` and
  `known limitation` are the reasons one does not. `scripts/check-known-defects.sh` names what holds the release, and
  nothing is published, on nuget.org or on GitHub Packages, until it passes
  ([#2811](https://github.com/eQuantic/equantic-ui/issues/2811)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
