# Proposal

Closes #2292, a sub-issue of #2328 (a page reaches its first working click with fewer bytes than Blazor Server's), under
epic #2327.

## Why

A page in a named culture (pt-BR, en-PT, de-DE) writes that culture's format data into its document, in
`window.__EQ_CULTURE__.format`: the number symbols, the patterns and the calendar's names, about 9 KB. That text is the
same for every page and every visitor of the culture. Yet it is read again on every page, and sent uncompressed, since a
document is not compressed. #2283 linked what every page carries alike (the shell's files, a theme the runtime does not
carry) and left only the invariant culture out of the document, because the runtime carries it.

## What Changes

- **A named format culture's data is a linked file.** It is a classic script under the shell's folder,
  `/_equantic/shell/culture.<name>.<hash>.js`, which sets `window.__EQ_CULTURE_FORMAT__` to the culture's name and
  format. It is answered `immutable` and compressed, like the theme's script. The document links it before the boot
  module, after its content, so the first paint waits for nothing, and `__EQ_CULTURE__` carries the culture's name and
  no `format`.
- **Any instance answers any culture's address.** The address carries the culture's name, so an instance that never
  rendered that culture writes the same file and checks the hash. A name .NET does not know, or a hash that is not the
  file's, is not found.
- **Boot installs the linked data before hydration**, as it installed the inline data. When the script did not run (it
  was blocked, or the file was not found), the page formats through `Intl`, as a page with no data always did.
- **The guard.** A test fails when a named culture's format data is back in a document, and `DocumentBudgetTests`
  records the drop.

For a developer: nothing to write. The switch with no reload still fetches `/_equantic/culture/{name}.json`.

## Parts reached

- `eQuantic.UI.Server`: `ShellResources` (a resource per format culture), `CultureBridge.BuildCultureData`, the shell's
  template and `UIExtensions`. No public or developer surface moves.
- The SDK's boot (`Resources/boot.ts`): it reads `window.__EQ_CULTURE_FORMAT__` when `__EQ_CULTURE__` carries no
  `format`.

## Principles

- §1 and §2: the developer writes nothing, and the SDK decides where the data travels.
- §6: Flutter's answer first (`design.md`): a locale's data is fetched and awaited before the localized tree builds.
- §9: the structural fix is the mechanism #2283 already built for the theme's data, reused rather than a second one.
