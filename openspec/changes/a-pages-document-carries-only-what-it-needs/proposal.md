# Proposal

Closes #2283, a sub-issue of #2194 (the runtime's size and the benchmark that measures it).

## Why

For the same page, the document an eQuantic.UI server sends was four to seven times Blazor Server's: 1,609,146 bytes on
the benchmark's `/grid` against 333,822, 56,721 on `/form` against 7,495. A document is never compressed, since it
answers one visitor and may hold a secret beside text that visitor put there, so every byte crosses as it is. Measured
before anything changed (the issue's first comment), what was not the page's DOM was 82% of `/form`: the theme's
stylesheet (16,780 bytes), the theme's data (11,764, for Photon's theme, which the runtime already carries), the culture
data (9,230), the template's own comments and a nonce on every element of an app that writes no policy. On `/grid` the
markup was 92% of the document and its class attributes 76% of the markup, every button among them naming seven atomic
classes for one reset of the user agent's button.

## What Changes

- **What every page carries alike is linked, not written.** The shell's frame rules, the faces the theme ships and the
  theme's stylesheet are one file per theme mode, `/_equantic/shell/<hash>.css`, linked from the head; the data of a
  theme the runtime does not carry is `/_equantic/shell/<hash>.js`, a classic script before the boot. Both are named by
  the hash of their text, answered `immutable` and compressed like the runtime's set, and any instance of the app
  answers any of them, since their text is a function of the app's options alone.
- **Nothing the runtime already holds is sent.** Photon's theme, chosen or not, crosses no data; the invariant
  culture's format, which the runtime boots in, is not written into `__EQ_CULTURE__`.
- **The template's comments stay in the template.** `HtmlTemplateEngine` drops `{{!-- … --}}`, and the shell's
  template writes its explanations that way; `window.__EQ_DEV__` is written only where it is true, `class` on `<html>`
  only when the app set one, and the import map without indentation.
- **The nonce is the policy's.** The shell stamps the request's nonce only when the app turned the policy on
  (`UseContentSecurityPolicy`); with none, nothing reads it.
- **A control's reset is one class.** Every pressable, enabled or not, carries `eq-press`, whose rule in the theme's
  stylesheet neutralizes the user agent's button (padding, background, border, font, colour, alignment and
  pointer-events), and an enabled one takes `cursor: pointer` from `eq-pressable`, on the web realizer and on its
  TypeScript twin alike, instead of seven atomic classes each.
- **What every layout box declares is one class.** Every `Box`, `Row` and `Column` carries `eq-box`, whose rule,
  first of the theme's class rules, says `box-sizing: border-box` and `pointer-events: auto`, on both web producers,
  instead of two atomic classes each; a box that paints nothing keeps its atomic `pointer-events: none`, which
  outranks the rule.
- **A budget per document.** Every route of the dashboard sample has its document's bytes recorded under
  `tests/eQuantic.UI.Server.Tests/Budgets/documents/`, one file per route, and `DocumentBudgetTests` fails when a
  document grows past its record by more than 1%, or shrinks by more than 5% without the record following it;
  `EQ_UPDATE_DOCUMENT_BUDGET=1` records them.

For a developer using the SDK nothing is written differently: no C#, setting or file changes. What the browser does
differently is fetch one stylesheet (and, for a theme other than Photon, one script) the first time, and keep them.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `served-document`: what every page carries alike is linked; the template's comments stay in it; the dashboard's
  documents are held to a budget.
- `content-security`: the nonce is written only under a policy.
- `document-theme`: the head links the shell's stylesheet before the app's CSS; Photon's theme crosses no data.
- `page-culture`: the invariant culture's format is not sent.
- `interaction-states`: a control's reset of the user agent's button is one class, and so is what every layout box
  declares.

## Impact

- The Server (`ShellResources`, the shell's template, `HtmlTemplateEngine`, `CultureBridge`, `UIExtensions`), the web
  realizer (`WebLoweringVisitor.Interaction`, `ThemeStylesheet`) and the runtime's lowering (`interaction.ts`). eqc,
  Photon, the SDKs and the templates are not reached.
- The public surface does not move (`PublicAPI.*.txt` unchanged); the developer surface does not either.
- The served runtime shrinks by a few bytes (the pressable's seven declarations and the layout boxes' two are gone from
  its lowering), recorded as this change's delta.
- No break. A page's stylesheet is now a file the browser fetches: an app whose own policy is written outside the
  SDK's and admits styles by hash only would have to admit `'self'` for it; the SDK's own policy admits it by nonce.

## Principles

Followed: a set derived, never listed (the budget's routes are the sample's declared ones); an instrument that fails
(the budget compares and fails, and is regenerated behind a variable); a twin pair changed on both sides at once (the
pressable's class); the structural fix over the patch (one class rule rather than seven atomic classes per control, one
cached file rather than the same bytes in every document).
