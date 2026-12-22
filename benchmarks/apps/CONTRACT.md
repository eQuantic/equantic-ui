# What the three BenchBoards implement

The harness drives the three apps by element `id`, never by markup, so this page is the contract each implementation
keeps. `id` and not `data-testid`: eQuantic.UI's vocabulary has no test attribute and speaks no target's language, and its
`Bookmark`, the neutral name for a node, is written to the web as the element's `id`. A field's id is on the element that
holds its `<input>` (the eQuantic.UI text input lowers it that way, and the Blazor apps wrap theirs the same way); every
other id is on the element itself.

Every id the framework itself makes (`eq-*`, `blazor-*`, `components-*`) is not part of the contract and is never read.

## Data

`shared-data` generates it from a seed (`DataGenerator.DefaultSeed`, 20260101), so every app and every run shows the same
bytes: 100 items for `/`, 1,000 rows for `/grid`. The generator is written here, not taken from the framework, which
only promises a seed's sequence within one version.

## `/`: the list

| id | what it is |
|---|---|
| `filter` | the filter field (case-insensitive, by name) |
| `sort` | sorts by name, ascending then descending on every press |
| `add` | adds `Added item N` at the end, status Todo |
| `count` | `{shown} of {all} items` |
| `sort-state` | `unsorted`, `ascending` or `descending` |
| `item-{id}`, `item-{id}-name`, `item-{id}-status`, `item-{id}-toggle` | an item; the toggle cycles Todo, Doing, Done |

## `/grid`: 1,000 rows by 6 columns

Select, Name, Region, Qty, Price and Total, all rows in the document (no virtualization, in any of the three).

| id | what it is |
|---|---|
| `sort-name`, `sort-qty`, `sort-total` | sort by the column, then reverse; the heading carries ` ^` or ` v` |
| `select-{id}` | the row's checkbox |
| `cell-{id}-name`, `cell-{id}-qty`, `cell-{id}-total` | the cells; a press on the quantity opens the editor |
| `edit-input`, `edit-save` | the editor's field and its Save: a number commits and recalculates the row's total and the grand total, anything else keeps the editor open |
| `grand-total` | `Total: {sum}` |
| `selected-count` | `{n} selected` |

## `/form`: eight validated fields

Seven text fields (`f-name`, `f-email`, `f-age`, `f-city`, `f-country`, `f-company`, `f-message`) and the checkbox
`f-terms`. The rules are `FormErrors` in `shared-data`, and they run on submit.

| id | what it is |
|---|---|
| `submit` | validates; a valid entry goes to the server |
| `{field}-error` | the message under an invalid field, absent when it is valid |
| `error-summary` | `{n} fields need attention`, absent when there are none |
| `confirmation` | `Thanks {name}, your reference is {BB-XXXXXXXX}`, the reference being the server's answer |

## Navigation

`nav-home`, `nav-grid` and `nav-form`, in the frame every route sits in.

## What each model does for what the page does

- eQuantic.UI: the page loads its data on the server (`IServerPrefetch`) and runs every gesture in the browser; the submit
  is a `[ServerAction]`.
- Blazor Server: the components run on the server over a circuit, with prerendering on; the submit is the in-process call
  its model offers.
- Blazor WebAssembly: the components run in the browser, with prerendering on; the submit is a POST to a minimal endpoint
  of the server project.

All three answer the submit with the same `Receipt` record.
