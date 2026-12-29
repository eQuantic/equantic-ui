- **2026-12-29 · An edit of many lines reads its text once**: replacing every match in 20,000 lines worked about 90 ms in a
  browser on an M4 and its undo 100, four fifths of it on one question
  ([#3325](https://github.com/eQuantic/equantic-ui/issues/3325)). Over a thousand matches are one edit over the stretch they
  span, and where its text ends was read by making a document of it, again for the colours, the hints, the problems, the undo
  and each place to go back to. #1120 had met the same question in the folds and asked it once for all of them there. The end is
  now read off the line breaks with nothing made, and a text is cut into its lines at the same breaks, where a `StringBuilder`
  took it a letter at a time. Both gestures work 11 ms, and a file of 100,000 lines opens in 70 where it took 112.
