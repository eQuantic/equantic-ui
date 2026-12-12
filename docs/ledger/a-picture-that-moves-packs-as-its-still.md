- **2026-12-10 · A picture that moves packs as its still, and main's README guard passes again**: a Bug under #2069
  ([#2200](https://github.com/eQuantic/equantic-ui/issues/2200)). #2193 put `hero.gif`, the same C# components on the
  web, native desktop, iPhone and Android, at the top of the README in place of `web-dashboard.png`, and main failed
  `ReadmeCapturesTests` on every system: the GIF had no record, and a picture moved. The README is every package's
  readme on nuget.org, which gives an animated image no control to stop it (WCAG 2.2.2), and GitHub gives one, so the
  owner kept the GIF on GitHub. A picture is now still, or a GIF whose record in `captures.json` names its still, the
  PNG of the same name, which `WritePackageReadme` writes in its place in every package's readme and
  `scripts/check-package-readme.cs` expects there. `hero.png` is a frame of each of the GIF's four parts, two by two.
  `web-dashboard.png`, no longer shown, left the folder, its record and the capture script. The guard fails with the
  still taken out of the record and with a still that moves. Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
