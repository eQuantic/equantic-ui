- **2026-12-26 · An open layer costs a frame what it adds**: a Bug
  ([#3021](https://github.com/eQuantic/equantic-ui/issues/3021)). The memory test of an open layer read 531 bytes on the
  merge queue's Windows runner, over its ceiling of 528, and took a pull request that touches no layer out of the queue.
  It read 506 in September and 523 on `main`. The September code was compiled again and read by the same program, and two
  things are in the number. In both months 75 bytes were the warm-up's: a recycled node keeps its list of children as long
  as it ever grew, so frames allocate until every node has held the longest one, frame 332 with 24 layers, and the test
  read frames 11 to 70. And 16 bytes were real, 432 a layer then and 448 now: each layer carried its own copy of what the
  host says of the person's input, the press, the focus, the pointer, the caret, the composition and the window, which
  grew with every feature that added to it. A frame holds one of those now, which all of its layers read, and a layer adds
  336. The four rulers of a scene read a steady frame now, in rounds until three in a row read no less, and two scenes
  that are compared are read in the same rounds, since a tier of the JIT that landed between them let one more object in
  every layer pass. Their ceilings came down to what they read: 352 bytes a layer, where that object reads 360 and fails.
  Proposed and archived through OpenSpec (`openspec/specs/frame-passes`).
