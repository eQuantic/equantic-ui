- **2026-12-25 · An app's options follow one rule, and are read from configuration**: a Task under #2353
  ([#2367](https://github.com/eQuantic/equantic-ui/issues/2367)). `AddUI` said one idea several ways: three settings had
  two doors each, and turning something off was said five ways. A switch is a property now, a feature is `Use…`, a list is
  `Add…` or `Allow…`, an object of settings is `Configure…`, and a test over the members fails on one against the rule.
  The switches, the theme's cookie, a Tag Manager container and the image optimizer are read from `Eq:UI`,
  `Eq:ThemeCookie`, `Eq:Gtm` and `Eq:Images`, under what the code says, and checked as the app starts. The shell's lambdas
  run once the app's services exist, so a package writes what configuration said of it. The image cache left the project's
  `obj`, which a published app does not have, for a folder of the app's own under the system's temporary folder, which no
  other user of the machine can open
  (`openspec/specs/server-setup`).
