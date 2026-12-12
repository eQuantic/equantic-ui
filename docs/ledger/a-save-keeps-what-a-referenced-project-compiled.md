- **2026-12-11 · A save keeps what a referenced project compiled.** Every save of any page of an app that referenced a
  project or a source package compiled again each referenced type a module imports, about 870 ms of a 957 ms save over
  the formula package. A warm build keeps those compiles as it keeps the app's own, and a change to the container's
  registrations compiles everything again, which also closes a stale `services.provide` after a lifetime edited inside
  a method. The dashboard's `/sheet` calculates again, and its fastest warm save is 463 ms against a ceiling of 1500
  ([#2224](https://github.com/eQuantic/equantic-ui/issues/2224)).
