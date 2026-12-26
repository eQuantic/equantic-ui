- **2026-12-25 · A list is whose it was in .NET once the page hydrates**: a component that loads on the server and
  takes a list from its page held a copy of it in the browser, so what it added never reached the page, and two
  instances that took the same loaded list shared one. An object the server left as it was handed stays the page's, and
  what was loaded is copied for each instance that takes it. `ComponentTester` draws a page a test changes the same way
  ([#2942](https://github.com/eQuantic/equantic-ui/issues/2942),
  [#2943](https://github.com/eQuantic/equantic-ui/issues/2943)).
