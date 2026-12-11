- **2026-12-11 · The Mac's real-window test asks Finder off the main thread, and a timeout says what the child wrote**: a
  Bug under #2069 ([#2234](https://github.com/eQuantic/equantic-ui/issues/2234)). The real-window lifecycle test of #2232
  timed out on its first GitHub macOS runner while its twin, which takes the same steps, passed in 4 s. Its window host
  ran `open -b com.apple.finder` inside the lifecycle listener, on the main thread, and a Finder that had to start first
  held the window's loop still past the deadline. `ChildProcess.Run` then killed it and said nothing of how far it got.
  Finder is asked off the main thread now, and a child killed at its deadline is reported with the last lines it wrote.
