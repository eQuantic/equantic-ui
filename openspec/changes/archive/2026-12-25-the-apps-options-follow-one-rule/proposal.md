# The app's options follow one rule and are read from configuration

## Why

What an app writes first, in `AddUI`, said one idea several ways (#2367, AR-4 of the 1.0 review). Three settings had two
doors each (`EnableSsr` and `WithSsr`, `DisablePoweredByHeader` and `WithoutPoweredByHeader()`, `HtmlShell` and
`ConfigureHtmlShell`), turning something off was said five ways, and a list was added to three. A developer who learned
`UseTheme` could not guess `WithSsr`, and each pair is two members to keep for a major. Three classes of settings that
vary per environment (`UIOptions`, `GtmOptions`, `ImageOptimizationOptions`) could be said in code alone (AR-2), so a
staging deployment needed a build of its own, and the image cache's default was a folder of the project's `obj`, which a
published app does not have.

And the server's own work was promised to apps (#2374, AR-14): the shell's template, the hot-reload stream, the renderer and
the capabilities of a render were public, so a change to any of them would be a break after 1.0, and the template's helper
offered `Set` on every `Dictionary<string, string>` of a Program.cs.

## What Changes

- One rule for `UIOptions`, `HtmlShellOptions` and the settings classes, written in `UIOptions`' summary and held by a test
  over their members: a switch is a property, a feature is chosen with `Use…`, a list is added to with `Add…` or `Allow…`,
  an object of settings is configured with `Configure…`.
- `Eq:UI`, `Eq:ThemeCookie`, `Eq:Gtm` and `Eq:Images` are read from configuration, under what the code says, and checked as
  the app starts.
- The shell's lambdas run when the app's services are known, so a package writes what configuration said of it, and one may
  take the services.
- The image cache's default is a folder of the app's own under the system's temporary folder.
- Fifteen types of the server's own work, and `UIExtensions.BuildId`, leave the public surface.
- **BREAKING**: the members the rule replaces go, with no forwarder (`tasks.md` lists each with what an app writes instead).

## Impact

- `eQuantic.UI.Server`, `eQuantic.UI.Gtm`, `eQuantic.UI.Images`, `eQuantic.UI.Primitives` (`PageAttribute`), the two chart
  packages, the samples, the template, the wiki in its five languages.
- Specs: `server-setup`, `developer-surface-names`, `image-optimization`, `consent`, and the ones that name a member that
  changed (`served-document`, `document-theme`, `document-metadata`, `page-routes`, `content-security`).
