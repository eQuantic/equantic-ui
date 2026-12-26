- **2026-12-26 · An open layer costs a frame what it adds**: a Bug
  ([#3021](https://github.com/eQuantic/equantic-ui/issues/3021)). The memory test of an open layer read 531 bytes on the
  merge queue's Windows runner, over its ceiling of 528, and took a pull request that touches no layer out of the queue.
  It read 506 in September and 523 on `main`. The September code was compiled again and read by the same program, and two
  things were in the number. About 75 bytes were the JIT's: ten frames of warm-up read code whose first tiers still
  allocate what the last one keeps on the stack, as the pressed frame's ruler had done until
  [#2008](https://github.com/eQuantic/equantic-ui/issues/2008), and how many a run catches is the machine's. And 16 bytes
  were real, 432 a layer then and 448 now: each layer carried its own copy of what the host says of the person's input,
  the press, the focus, the pointer, the caret, the composition and the window, which grew with every feature that added
  to it. A frame holds one of those now, which all of its layers read, and a layer adds 336. The four rulers of a scene
  read a steady frame, past the JIT's last tier, and their ceilings came down to it: 352 bytes a layer, where one more
  object reads 360 and fails. The review found that a warm-up of a fixed length still stopped a tier short and let that
  object through when a few tests ran alone, so a ruler reads in rounds, until three in a row read no less. Proposed and
  archived through OpenSpec (`openspec/specs/frame-passes`).
