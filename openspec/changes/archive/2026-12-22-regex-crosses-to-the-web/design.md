## Prior art

- **Flutter.** Dart has one flavour, ECMAScript's, on every platform: `RegExp`'s own documentation says it has "the
  same syntax and semantics as JavaScript regular expressions"
  ([`regexp.dart`](https://github.com/dart-lang/sdk/blob/main/sdk/lib/core/regexp.dart)), the native VM carries an engine
  of that flavour, and on the web a `RegExp` is the browser's own, a bad pattern a `FormatException`
  ([`regexp_helper.dart`](https://github.com/dart-lang/sdk/blob/main/sdk/lib/_internal/js_runtime/lib/regexp_helper.dart)).
  The cost is the flavour: `\w` and `\d` are ASCII, and `.` takes half of an emoji unless the author asks for `unicode`.
  Its own fields filter with it (`FilteringTextInputFormatter`), so a filter means one thing on every target.
- **Blazor.** WebAssembly runs .NET's own library in the browser, so a pattern is .NET's by construction, and the page
  downloads the engine with the runtime. `RegexOptions.Compiled` is ignored where code cannot be compiled at run time
  ([`Regex.cs`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Text.RegularExpressions/src/System/Text/RegularExpressions/Regex.cs)),
  and Blazor Server matches on the server, a round trip for each keystroke a field checks.
- **.NET MAUI.** The app is .NET on every platform, and the engine is .NET's: there is nothing to cross.

What this takes from Flutter is the property its choice buys: one flavour, so a pattern means the same on every target.
The flavour is .NET's rather than JavaScript's because the language is C#: the same `Regex` runs on the server, on Photon
and in the browser, and a pattern that read `é` as a letter in two of them and not in the third is what the conformance
suite exists to refuse. It differs from Blazor in the price: the browser's engine runs the pattern, and only the page that
uses one downloads the reader of .NET's syntax.

## Context

The runtime carries .NET's behaviour as twins: `StringBuilder`, `Dictionary`, `decimal`, the dates. A regular
expression has none, and its nearest JavaScript peer disagrees with .NET in the classes, the anchors, the line
ends, the group numbers and the case (measured in #1131).

## Goals / Non-Goals

**Goals:**

- The answers .NET gives, on both targets, for every pattern the twin accepts.
- One refusal, in the build or when the pattern is built, for what it cannot match as .NET does.

**Non-Goals:**

- A regular expression engine of our own: the browser's runs the pattern.
- The match timeout: it is accepted and not enforced, since JavaScript cannot interrupt a match.
- `RightToLeft`, the captures of a repeated group, the span members and the source generator.

## Decisions

- **A translator, written once in the runtime.** The runtime's `Regex` parses the pattern with .NET's grammar, its errors
  .NET's at .NET's offsets, and writes a `RegExp` source WITHOUT the `u` flag, so the browser walks UTF-16 code
  units as .NET does (`.` takes half of an emoji on both):
  - every class is a set of code-unit ranges written out whole: `\w` is .NET's `[\p{L}\p{Mn}\p{Nd}\p{Pc}]`, `\s`
    its `[\f\n\r\t\v\x85\p{Z}]`, `\b` the lookarounds over the word characters and the two joiners, a negation
    the complement, a subtraction the difference. The categories are the platform's property escapes, read once
    over the BMP, as `char.GetUnicodeCategory` already reads them: measured equal to .NET 10's but for the
    characters a later Unicode added;
  - `IgnoreCase` takes in, for each letter and `[…]`, the units whose simple lower case is the same, with the
    dotted and dotless `i` as the culture's `RegexCaseBehavior` has them, and the three cased categories read as
    all of them; measured equal to .NET's over the BMP in the invariant culture, en-US and tr-TR. So an inline
    option scopes as .NET's does. A class that stands alone, `\w` or `\W`, takes none in, as in .NET: it shows under
    `ECMAScript` alone, where the Kelvin sign is a `k` in `[\w]` and none in `\w`;
  - `.` as `[^\n]`, and `$`, `^`, `\A`, `\z`, `\Z` as lookarounds over `\n` alone;
  - `ECMAScript` as .NET reads it: ASCII's classes with the dotted capital I in `\w`, and its backreferences;
  - the groups numbered as .NET numbers them, unnamed before named, with a map from .NET's numbers to the
    `RegExp`'s, through which a backreference, a match's groups and a replacement read; an atomic group as a
    lookahead captured and read back, or in a lookbehind, which both engines read from the right, as a lookbehind
    captured after its backreference in the text.
- **A pattern is read twice, as .NET reads it.** The first reading finds the groups and takes every escape, class and
  comment on its way, and the second builds the tree. One reading would take the same sound patterns, but it reports the
  first error a reader meets and .NET reports the first its first reading meets, and a group's number has to be known
  before a backreference that comes earlier. A replacement is read with the same reader of numbers and names.
- **What cannot be written is refused.** A `NotSupportedException` naming the construct, when the pattern is built:
  never a pattern that matches differently.
- **`NonBacktracking` is refused what .NET refuses it.** The browser's engine could match a lookaround, an atomic
  group or a backreference whatever the option says, and the page would answer where the server throws. So the twin
  throws .NET's own refusal, in its words, for the construct .NET names. .NET reads a few lookarounds away before it
  looks, `(?=^)` or the loop of `(?=a)?`, and the twin refuses those too: following it there would copy an optimizer's
  rewrites to take a pattern that says nothing.
- **Matching walks as .NET walks.** `Match`, `Matches`, `Replace`, `Split` and `NextMatch` drive the `RegExp` from a
  start, and step one code unit past an empty match, as .NET does.
- **A replacement is read by .NET's rules.** `$1`, `${name}`, `$&`, `` $` ``, `$'`, `$+`, `$_` and `$$`, a group
  that does not exist written as it is.
- **eqc maps by member.** `RegexStrategy` writes `new Regex(…)`, the statics as the twin's (`Regex.isMatch(…)`,
  `replaceEach` for a `MatchEvaluator`) and `Match.Empty` as `Regex.emptyMatch()`, the members of the five types as
  the twin's own, and the indexers through the twin's `item`. What stays out keeps its diagnostic. A type crosses as
  the class `RegexStrategy.TwinOf` names, asked by an annotation (`TsStandIn`), a type test (`PatternConverter`) and
  `OfType`, so .NET's `Match` is never a name the module writes and nothing defines.
- **The twin is an entry of the runtime's set of its own, never the core's.** The translator is about 10 KB gzip,
  measured minified, on a core of about 180 KB that every page downloads, and only a page that matches a pattern needs
  it (#2196: the core is what the boot reaches). `standalone-modules.ts` names the hand-written modules kept out of the
  core, the test that writes the twins copies the list into `modules.generated.json`, and `eqc runtime-set` builds an
  entry of each, the module whole, as it builds one for a module that owns a deferred lowering. The strategy adds
  `Regex` to the module's runtime names, and the manifest imports it from `@equantic/runtime/regex.js`. The set's
  names are one namespace and `Group` is the vocabulary's, so the classes a page never names as .NET does carry a
  `Regex` prefix (`RegexMatch`, `RegexGroup`), and the statics are `Regex`'s own, so a page imports one name.
  `ServedRuntimeCoreTests` fails when the core reaches a module of the list. The entry reaches the aggregator besides, as
  every twin does: the bundler puts together what the same entries reach, so an entry that reached the culture and the
  exceptions alone took them into a chunk of their own, 551 bytes gzip and one request more on every page. The same
  tests fail when an entry splits the core. What the core pays is 41 bytes gzip: .NET's pattern error gains its base type.

## Risks / Trade-offs

- A pattern the browser runs slowly runs slowly: there is no timeout. → The timeout is documented as not enforced.
- A loop whose body may match nothing, and a capture in a loop that may leave it unset, part the two engines (ES's
  `RepeatMatcher` refuses an empty turn and forgets a capture between turns). → Refused, found by the seeded
  comparison; a pattern a person writes rarely has either.
- .NET's backtracking engine makes some loops atomic ahead of a word boundary and then misses a match its own
  `NonBacktracking` engine and the documented semantics find (`\W+\B` over two spaces and a letter, `a[^aA]{1,2}\b`
  over `a.Iz`). → The twin gives the documented answer: where .NET's two engines disagree, .NET has no one answer,
  and the seeded comparison counts such a case apart when the twin's answer is the `NonBacktracking` one.
- .NET 10's own engine can turn forever over a loop whose body may match nothing, taking memory as it goes, which
  ended the seeded test's host with no message. → The test asks the twin first and .NET only what the twin takes.
- The categories follow the browser's Unicode. → The same choice `char.GetUnicodeCategory` made; the characters a
  later Unicode added are the only difference measured.
