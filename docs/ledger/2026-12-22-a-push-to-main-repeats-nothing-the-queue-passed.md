- **2026-12-22 · A push to main repeats nothing the merge queue passed.** The queue runs the whole CI on the commit main
  then fast-forwards to, and main's push ran it all again. From 2026-12-19 to 2026-12-22, 22 of main's 25 push runs were of
  a commit a green queue run had proved, and the 25 took 81 macOS jobs and 456 others, while the next groups waited for the
  same machines. Its one output, the packages for GitHub Packages, had been refused as already there. Main now reads the
  queue's run by commit and by required check, back to the last commit whose run skipped none, and runs everything only for a commit nothing proved, or once when the
  declared packages or the pipeline change, since the caches pull requests read are the ones main saves
  ([#2679](https://github.com/eQuantic/equantic-ui/issues/2679)).
