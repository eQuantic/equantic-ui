# What was done before the page is live counts

## Why

Closes #2874.

The server's fields are on screen as soon as the document arrives, and the page's module comes when the network brings it. What a person
types in between stays in the field through hydration, and nobody tells the page: its state still holds the value it was built with, so its
next render, for whatever reason, writes that value over what was typed. A sign-in form filled in on a slow connection empties itself as the
password's field is reached, and one that is sent before any render sends nothing.

Two more places lose it sooner. A part the server could not measure is drawn again by the client, and so is a whole page whose markup does
not hold the client's tree: the field on screen is replaced by an empty one, under the person who is typing in it.

## What Changes

- Once a page is mounted, each field a person used before is told to it as the browser would have: `input`, and `change` for one the
  person is done with. So `onChanged` runs with the text, and the next render draws it.
- A field the client draws in the place of a served one takes what was typed, ticked or picked there, and the focus with its caret.
- A field whose value the browser writes by itself, a range with none in its markup or a colour, is not one a person used, and the picks of a
  list are what a person did as well.

Nothing an app writes changes, and no public surface moves. The served runtime grows by the module that does it, in the core, since every
page may be hydrated.
