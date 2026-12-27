# Proposal

Closes #3043, a Bug under #2901.

## Why

The theme's rules, the faces' rules and the readable form of a page's markup were written with
`StringBuilder.AppendLine`, which ends a line as the host's operating system does. A page served from Windows carried 287
bytes more than the same page served from anywhere else, and the stylesheet an app links is named by the hash of its text,
so two servers of one app behind one address named two files for one theme. `DocumentBudgetTests` holds a document to its
record with a margin of 1%, and those bytes took a third of it on a small page: `/uploads` passed on Linux and failed on
Windows in #3040.

## What Changes

- **A line of what the server sends ends with one `\n` on every host.** `ServedText.Line` is the one way the web realizer
  ends one, and the theme's stylesheet, the faces' rules and `HtmlRenderer`'s readable form write through it.
- **A guard reads the source** of each project that writes what a server sends and refuses a line end taken from the host,
  so a new one fails on a Mac and on Linux too, where the two are the same byte.

Reaches the web realizer alone. No public surface and no developer surface moves. A document served from Linux or a Mac
does not change by a byte, and one served from Windows becomes the same.
