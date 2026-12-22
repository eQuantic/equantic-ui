- **2026-12-22 · A design test no longer passes by the order the tests run in.** The palette's test failed on Windows in a
  merge group: its fixture wrote the references a session compiles against from what the test host had loaded, and the
  component library was there only when another test had reached it first. Nine fixtures wrote that list and two lacked the
  line that named the library. It is written once now, from the list .NET starts the test host with
  ([#2717](https://github.com/eQuantic/equantic-ui/issues/2717)).
