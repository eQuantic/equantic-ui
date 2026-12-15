# Proposal

Closes #2385, a sub-issue of #2069 (the transpiler's fences hold on every path, part six), under #157.

## Why

A page the browser builds declares a family the document has no face of only once it has asked for every file of the
family, a `HEAD` to each file's identity, and seen every one answered. The runtime judged each answer by its status and
left it unread. Chromium cancels a request whose answer is left unread and reports it `net::ERR_ABORTED`, on a page that
never left: measured on `/sheet-goldens` reached by a link, and on a page asking for the file by hand, where a `HEAD`
left unread or with its body cancelled was aborted, and one read to its end, or any `GET`, completed. DevTools showed a
cancelled request for every face a browser-built page declared, and `every-route.spec.ts` failed on main on
`/sheet-goldens`, whose section theme names a face only that page declares.

## What Changes

- **Every answer is read to its end.** The runtime reads each `HEAD`'s answer, empty as it is, before it judges the
  file by its status, so the browser completes the request. An answer it cannot read to its end is still judged by its
  status, as before.
- **The watcher forgives nothing new.** `every-route.spec.ts` stays as it is: it forgave an aborted request only for
  the event streams, and the page no longer aborts one.

For a developer: nothing to write, and nothing changes in what a page draws. A browser-built page that declares a face
no longer leaves a cancelled request in the network panel.

## Parts reached

- The runtime: `face-declarations.ts`, which the Server bundles into the served runtime. No public or developer surface
  moves.

## Principles

- PROVING: the defect is shown in the browser that reports it (Chromium), and the unit case that holds the fix fails
  with main's runtime.
