# Proposal

Closes #2289, a Task under #160 (Instruments that fail, not warn).

## Why

The documentation site's phase 5 split the three longest wiki pages, in the five languages. Components
ran to 2,100 lines, and the catalog a reader opens it for sat between the component model and an
interaction contract of 27 sections. It now keeps the component model, a base of the app's own and the
catalog, and four pages beside it take what the components share: Interaction and Accessibility, Fields
and Styles, Lists and Data, and Layout, Links and Overlays (wiki `3809ed9`). Code Editor and Photon now
say what an app writes, and how each draws moved to Code Editor Internals and Photon Engine Internals
(wiki `3ae92e6`).

"Documentation and the ledger" names no page for a section, so a session writes where the page used to
hold it. Three open wiki branches were cut before the split and edit Components. Two edit sections that
moved, and conflict on Components in the five languages against master: `feat/a-component-holds-its-focus`
(`RawGestureDetector`, now on Interaction and Accessibility, and editing a `TreeView` in place, now on
Lists and Data) and `feat/buttons-fields-and-revealed-actions-take-the-developers-glyph` (the content a
component takes in place of a string, now on Interaction and Accessibility). The third,
`feat/list-detail-titles-take-the-developers-content`, edits the catalog, which stayed, and merges
there without a conflict.

## What Changes

- The Workflow's "Documentation and the ledger", the same text in `CLAUDE.md` and `AGENTS.md`, gains a
  rule: a section goes on the page of its kind. It names what Components holds, the four pages beside
  it and what each takes, and the Internals pages of Code Editor and Photon, and it says that a wiki
  branch cut before a split carries its change, whole and in every language, to the page its section
  moved to.
- The `working-agreement` spec gains the requirement.

## Impact

- `CLAUDE.md`, `AGENTS.md` (the Workflow section, alike: `WorkflowSectionTests`).
- `openspec/specs/working-agreement/spec.md`.
- No code, and no wiki page: the split is already on the wiki's master, where the SDK's wiki guards pass.
