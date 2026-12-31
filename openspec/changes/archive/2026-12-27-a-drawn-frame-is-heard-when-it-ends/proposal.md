# Proposal

Closes #3173, a Bug under #3142.

## Why

A native frame that was drawn is refused as a page that hangs. The engine gives the process that draws one ten seconds, and
it read what the process wrote with asynchronous reads, which are told on a thread of the host's pool and on Windows hold one
for as long as the process lives. When every thread of the pool is busy, a read waits its turn, and so does the news that the
process ended. Measured on a Windows runner over twenty runs of the engine's tests, 280 frames: the process of one lived
244 ms and the engine heard its end 7.6 seconds after it started, and fifteen others were heard after more than two seconds
with a process that lived less than half of one. The compiler this engine runs keeps the pool busy, and a page that hangs
holds two of its threads.

A test of the preview failed in two runs of CI, one of them a merge group, on pull requests that touch nothing of the
preview: its first frame was refused after ten seconds, each time beside the test of a page that hangs. It did not say why,
so the issue read it as a slow start of .NET, which none of the 280 frames had. A server that hosts the engine beside its
own requests meets the same refusal for a page that is well.

## What Changes

- **The engine hears its child on threads of its own.** Each stream is read on one, and the thread that asked for the frame
  waits for the exit. Nothing of the wait needs the pool.
- **The host gives a frame its time.** `DesignEngineOptions.FrameDeadline`, a `TimeSpan`, is ten seconds unless the host
  says otherwise, and the reason a frame is refused with names the time it had. A session given no time, a negative one or
  more than a wait can hold is not built.
- **A test of a frame decides on the frame.** The tests' sessions have a time no busy machine reaches. The two tests that
  are about the time give a second and a half of their own, where one used to spend ten, and the test that compares two
  frames says why the first was refused when it is.

Reaches the design engine alone, whose surface is a tool's. The stdio host keeps the ten seconds. Neither SDK, no app and no
target sees a difference.
