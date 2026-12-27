- **2026-12-27 · A native frame is heard when it ends, and its time is the host's to give.** A test of the preview failed
  in two runs of CI, a merge group's among them, on a frame refused after ten seconds. Measured on a Windows
  runner over 280 frames, no process was slow: one lived 244 ms and the engine heard its end 7.6 seconds after it started.
  The engine read its child with asynchronous reads, which are told on a thread of the pool and on Windows hold one, and
  the compiler it runs keeps the pool busy. It now reads each stream on a thread of its own and waits for the exit where the
  frame was asked for, so a server whose threads are all taken still hears it. A frame's time is
  `DesignEngineOptions.FrameDeadline`, ten seconds unless a host says otherwise, and a refusal names the time the frame
  had. The tests' sessions have five minutes, so a test of a frame decides on the frame, and the two that are about the
  time give a second and a half of their own ([#3173](https://github.com/eQuantic/equantic-ui/issues/3173)).
