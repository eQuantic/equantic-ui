# Design

## Prior art

- **Flutter** (`docs/FLUTTER-PARITY.md` has no row for locale data). A locale's data is loaded, not compiled into every
  frame:
  - `Localizations` builds the localized subtree only after every delegate's `load` has completed
    (`packages/flutter/lib/src/widgets/localizations.dart`, `_loadAll`). A `SynchronousFuture` lets data already in hand
    skip the wait.
  - `package:intl`'s `initializeDateFormatting(locale, url)` (`date_symbol_data_http_request.dart`) fetches a locale's
    date symbols and patterns over HTTP and returns a `Future`, which an app awaits before it formats a date.

  The data is fetched once per locale, kept apart from the page, and in hand before anything formats with it. This
  design keeps all three, without the asynchronous wait: a classic script has run before the boot module does.
- **Blazor WebAssembly** loads ICU's data as a file of its own, `icudt.dat` or a shard such as `icudt_EFIGS.dat` for
  `en-*`, `fr-FR`, `es-ES`, `it-IT` and `de-DE`, chosen by the app's culture settings and cached as a boot resource
  ("Blazor globalization and localization", ICU support). **Blazor Server** formats on the server and sends text, so
  its browser holds no culture data.
- **.NET MAUI** reads the device's culture through the platform and holds no data of its own to ship.

What we do differently: a file per culture (smaller than a shard of ICU), written from .NET's own `NumberFormatInfo` and
`DateTimeFormatInfo` (so the browser formats as the server did, which `Intl` does not guarantee), and linked by the hash
of its text, so a release that changes the data changes the address.

## Decisions

1. **The shell's mechanism, not a new one.** #2283 serves what every page carries alike from `/_equantic/shell/`, by the
   hash of its text, `immutable` and compressed. The theme's data there is a classic script linked before the boot
   module. The culture's data is the same kind of thing (per app and culture rather than per app), so it is another
   resource of `ShellResources`.
2. **The name is in the address.** The theme's files are a function of the app's options, so every instance knows
   every hash at start. A culture's file is a function of a culture any request may name, so the address is
   `culture.<name>.<hash>.js`. An instance computes the file for `<name>`, compares the hash and answers or refuses.
   Only a culture .NET knows (`predefinedOnly: true`) gets a file, so the set an instance keeps is bounded.
3. **A deferred script in the head.** A deferred classic script and a module run after the parse, in document order, so
   it has run before the boot module, which reads the data synchronously, as it read the inline data, and hydration
   still happens in the culture the server rendered. Deferred, it blocks no first paint (`FirstPaintTests`). In the
   head, it is asked for beside the modules: placed after `#app`, as the theme's data was, a cold visit asked for it
   only once the last byte of the content had arrived, and the boot waited one more round trip for it. The theme's
   data moves to the head for the same reason.
4. **The script names its culture.** `window.__EQ_CULTURE_FORMAT__ = { name, format }`. Boot installs it only when
   `name` is the page's format culture, so a stale file can never format a page in another culture.
5. **Only .NET's own culture has a file.** The file of `pt-BR` is what .NET ships under that name, so every instance
   writes it alike. A request's culture can be another object of the same name: one the app changed (a currency symbol
   set in `RequestLocalizationOptions`), or a user override on Windows. Its data is compared with the file's (the same
   serialization the document carried before, once per request), and when they differ the page links no file and its
   document carries the data, as before. Linking it would have handed the browser .NET's data while the server
   formatted with the app's, or a file another instance cannot write.
6. **Another instance's hash is answered, not refused.** The file's text is .NET's data for the culture, which ICU
   gives, and two instances on different images (a rolling update of the base image, Windows and Linux nodes) can read
   the same culture differently and write two hashes. An address of a culture .NET ships under a hash the instance does
   not write is answered with the instance's own file for it, `no-cache`, since that text is not the address's. The
   page then formats with data that may differ from its server's in a pattern or two, where a 404 left every number
   and date to `Intl`.
7. **When the file did not run, `Intl` formats the page.** That is the runtime's answer for a culture installed with no
   data, the one it gave a page with no data before #471. It needs a blocked or missing script, which a page's own
   modules would suffer too.
