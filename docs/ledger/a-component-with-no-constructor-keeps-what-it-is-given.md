- **2026-12-28 · A component with no constructor keeps what its caller gives it, in the browser too**: `new Step { GlobalKey = _step }`
  and `Step(key: "a")` cross as `new Step({ … })`, and the twin of a component that declares only its `Build` was written with no
  constructor, so the runtime's root component assigned the key, the bookmark and the rest first, the classes below it started
  their fields over them, and a list of such components matched its items by position
  ([#3275](https://github.com/eQuantic/equantic-ui/issues/3275)). The emitter wrote a constructor where there were parameters to
  take, members to start or a body to run, and writes one for every component that can be constructed now.
  Found by the page that proves a node brought into view (#676), whose step is such a component
  (`openspec/specs/transpiler-classes`).
