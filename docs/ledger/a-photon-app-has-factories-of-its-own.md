- **2026-12-23 · A Photon app has factories of its own**: only the web SDK generated the factories of an app's components, so a
  file a web app and a Photon app both compile had to write `new SettingRow(…)`, and what the docs call the one way to compose
  did not hold on the native track. The generator of the factories and the one of the `[FormModel]` forms are compiled from the
  same files into the assembly each SDK already ships, the native SDK hands them the referenced projects as the web's does, and
  it writes what they generate to disk, where the visual editor reads it. The editor refused every Photon app until now: the
  preview compiled its sources with the warnings the SDK silences, and an experimental API is one that stops a compilation. The
  Studio sample calls what it shares with the dashboard by its factories, but for the two pages among them, and the native
  template composes a component of its own. On both SDKs a component with a `required` member its caller sets has no factory:
  the one written for it did not compile. Neither did one whose constructor has a default with a line break in it, an infinity
  or an enum's value under a nullable type, or a `params` array after a default, which is now a parameter the caller may leave
  out. And an app that treats warnings as errors builds with a component marked `[Obsolete]` or `[Experimental]`, whose factory
  carries the mark. Proposed and archived through OpenSpec (`openspec/specs/component-factories`, `openspec/specs/design-engine`),
  [#2744](https://github.com/eQuantic/equantic-ui/issues/2744).
