# Tasks

## 1. The measure

- [x] 1.1 The goldens step timed on the five latest runs that passed it: 17 to 29 seconds
- [x] 1.2 The run that lost its runner read: the step started at 10:34:41Z, and GitHub lost the runner at 11:20:17Z
      with no log

## 2. The limits

- [x] 2.1 The goldens step stops at 10 minutes
- [x] 2.2 Every wait on Chrome and on the dashboard is bounded and fails naming itself, the run's 5 minutes bound them
      all, and a socket that closes fails what waits on it at once
- [x] 2.3 Every picture is written as it is taken, and the step after it keeps them on any failure

## 3. Held

- [x] 3.1 The self-check every run makes first fails a wait that holds, at its bound and at the run's
- [x] 3.2 Against a Chrome that stops answering in each way (the socket, a capture, an awaited script, a closed socket,
      every answer slow), main's script hangs or fails naming nothing, and this one fails naming the wait
- [x] 3.3 The branch's step passes against the real Chrome and dashboard, locally (12 seconds) and on the macOS runner
      (23 seconds), every picture written as it was taken
- [x] 3.4 On a runner (Linux, since macOS had no capacity to take the probe), a Chrome stopped mid-run fails the step
      naming the wait with the pictures taken kept, and a step held past its limit is stopped with them kept as well
