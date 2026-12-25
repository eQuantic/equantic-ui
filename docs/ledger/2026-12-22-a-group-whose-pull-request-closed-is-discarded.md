- **2026-12-22 · A merge group whose pull request was merged past the queue has its run cancelled.** The sweep told a
  discarded group by its deleted ref. #2644 was merged by hand while it was in the queue, the queue made a group for it ten
  seconds later and never deleted the ref, and the run held a macOS runner with the queue empty. A group is live now only
  while its pull request is open too, and one whose commit reached main is still left to end
  ([#2715](https://github.com/eQuantic/equantic-ui/issues/2715)).
