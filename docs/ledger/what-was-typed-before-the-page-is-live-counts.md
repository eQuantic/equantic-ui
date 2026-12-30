- **2026-12-30 · What was typed before the page is live counts** ([#2874](https://github.com/eQuantic/equantic-ui/issues/2874)): the
  server's fields are on screen before the page's module arrives, and what a person typed in between stayed in the field while the
  page never heard of it, so its next render wrote the old value over it. Each field that was used says so once the page is mounted,
  with the events the browser would have sent, as React's experimental channel does. A range with no value and a colour stand
  at a value the browser writes, so a field is compared with what its own markup makes, and not with what the markup says. A part the
  client draws again, one the server could not measure or a page whose markup does not hold the client's tree, replaced the field
  under the person typing in it: the new one takes the words, the focus and the caret.
