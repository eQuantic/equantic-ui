- **2026-12-24 · A handler reads the fields its component's `SetState` wrote, and a test holds it**: a Bug
  ([#2264](https://github.com/eQuantic/equantic-ui/issues/2264)) that reported the benchmark's form page sending its terms
  as they were when its box was ticked and its form submitted in one burst. The runtime does not do it: `setState` runs its
  callback before it returns and leaves only the render for later. Two gestures in one task, over the library's own field,
  box and button, read right on `main`, on the commit that brought the benchmark and on the one before renders moved into
  the gesture's task (#2290), in a page and in a form below one. What the benchmark met was a 403: its proxy rewrote
  `Host`, the form's Server Action was refused as another site's, and the page kept what it had shown before the submit.
  The transform that keeps the host cured it, and the wait of two frames the harness had been given did not.
  `gestures-in-one-task.spec.ts` holds the case: it fails over a `setState` that puts its callback off. A value a parent
  hands down is the one of its last build, as Flutter's `widget.value` is, and this says nothing of it.
