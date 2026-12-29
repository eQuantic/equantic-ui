## Why

Closes #2836, a sub-issue of #190 (Flutter parity: the gaps that are work).

`TextEntry` takes `lines`, the height of the field in lines of its text, and lowers to a `<textarea>` on the web. The field an
app writes, `TextInput`, has no way to say it: a message, a note or a description with a title above, a line below and an
error means leaving the ready-made field and drawing its box, its title, its messages and its focus again around a bare entry.

The general capability: **the described field holds as many lines as the app asks for, and is the same field**.

## What Changes

- **`TextInput` and `FormInput` take `lines:`**, 1 when nobody says so. `TextInput(message, SetMessage, "Message", lines: 4)`
  is as tall as four lines of its text, whatever is typed in it, and what goes past them scrolls.
- **The first line stands where a field of one line has its text**, and the leading node, the prefix, the suffix and the
  trailing node stand beside it, each centred on it. The focus's thicker border still moves nothing.
- **Enter writes a line in it on the web.** On Photon an entry of several lines draws one and Enter submits it, whatever wraps
  it: that is #2925's. The box, and what stands beside the text, are the same on both targets.
- **A field of no lines, and one of several that hides what is typed, are refused where they are made**, with the reason.
- **A value that starts with an empty line keeps it in the server's page.** A parser drops the first line break of a
  `<textarea>` and of a `<pre>`, and the page wrote none for it to drop.

Nothing goes, and a field of one line is written as it was.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `text-entry`: the described field's lines, what stands beside them, and the first empty line of a value.

## Impact

- **Components** (`eQuantic.UI.Components`): `TextInput`, `FormInput`, the `TextInput` factory. Three signatures widen.
- **Web** (`eQuantic.UI.Web`): `HtmlRenderer` writes the line break a parser drops.
- **Runtime**: the twins of the two components, and nothing hand-written.
- **Photon**: no code. The described field is laid out by what it is made of.
- **eqc, the SDKs, the templates**: nothing.
- **An app that upgrades** changes nothing.
- docs/PRINCIPLES.md: the component is composed (§3) and gains no part of its own that an app could not write.
