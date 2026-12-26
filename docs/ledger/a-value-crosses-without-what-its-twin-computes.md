- **2026-12-26 · A value crosses without what its twin computes.** The server wrote every public property of a value it
  sent to the browser, and the browser threw the computed ones away: the twin eqc writes for a record answers them from
  a getter. On the benchmark's `/grid` that was a `total` in each of 1,000 rows. eqc now writes beside the bundle which
  members each twin answers, `_equantic/derived-members.json`, and the server leaves them out of a page's state, of a
  Server Action's answer and of a topic's payload, wherever the browser rebuilds the value on that twin. Where it reads
  the value as plain JSON, held as `object`, inside a class, of a package's type or by a generic component's own `T`,
  every member still crosses. The `/grid` page's HTML went from 62,202 to 58,718 bytes with gzip and from 39,382 to
  36,788 with Brotli, 1,312,326 to 1,298,932 before compression, and in Chromium it draws, sorts by total and
  recalculates an edited row as it did. Reading how a derived record is rebuilt showed that its map of members hid its
  base's, so a `long` or a `decimal` declared on the base arrived as text: a derived twin's map now names its bases'
  members too ([#2357](https://github.com/eQuantic/equantic-ui/issues/2357),
  [#2980](https://github.com/eQuantic/equantic-ui/issues/2980)).
