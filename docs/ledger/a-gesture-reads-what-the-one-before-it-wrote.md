- **2026-12-24 · A handler reads what the gesture before it wrote, and a test holds it**: a Bug
  ([#2264](https://github.com/eQuantic/equantic-ui/issues/2264)) that reported the benchmark's form page sending its terms
  as they were when its box was ticked and its form submitted in one burst. It was measured, and the runtime does not do
  it: `setState` runs its callback before it returns and leaves only the render for later. Two gestures in one task, over
  the library's own field, box and button and with no frame between them, read right on `main`, on the commit that brought
  the benchmark and on the one before renders moved into the gesture's task (#2290). The benchmark's parity check holds
  over its 35 steps without the frame its harness waits between gestures, on `main` and before #2290 as well. The wait
  stays in the harness, and `gestures-in-one-task.spec.ts` holds the case: it fails over a `setState` that puts its
  callback off.
