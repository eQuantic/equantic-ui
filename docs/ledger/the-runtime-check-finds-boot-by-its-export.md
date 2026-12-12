- **2026-12-11 · The runtime check finds boot by its export**: a Bug under #2069
  ([#2229](https://github.com/eQuantic/equantic-ui/issues/2229)). #2199 shortened the served runtime's locals, so `boot`
  is declared under a short name and exported as `boot`, and the two CI checks that looked for `function boot` failed
  `build-packages` on every run of main from 17f6821ec on. A pull request's own run skips that job, which is how the
  change went green. Both checks look for the export now.
