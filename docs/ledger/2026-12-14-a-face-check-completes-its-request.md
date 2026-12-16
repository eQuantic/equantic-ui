- **2026-12-14 · A face's check completes its request.** A page the browser builds asks for every file of a family it
  declares with a `HEAD`, and judged each answer by its status, leaving it unread. Chromium cancels a request whose
  answer is left unread and reports it `net::ERR_ABORTED`, on a page that never left, so DevTools showed a cancelled
  request for every face such a page declared, and `every-route.spec.ts` failed on main on `/sheet-goldens` reached by
  a link. The runtime now reads every answer to its end, empty as it is, before it judges the file, and the spec's
  watcher still forgives an aborted request only for the event streams
  ([#2385](https://github.com/eQuantic/equantic-ui/issues/2385)).
