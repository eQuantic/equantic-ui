## 1. The rule, beside the session both phone shells translate

- [x] 1.1 `TextInputSession.Leave` and `Carry`: what a keyboard typed after the caret left goes where the caret is

## 2. The Android shell

- [x] 2.1 A touch waits in the main thread's queue, at its own moment, while a keyboard is connected
- [x] 2.2 The keyboard follows a touch that moved the caret to a field, before the next frame
- [x] 2.3 The connection the caret left types what it still hears into the field pressed
- [x] 2.4 After a touch answered late, the keyboard starts over when the person pauses, unless the field needs its own at once

## 3. Proof

- [x] 3.1 What is carried and what is not, on the edits a keyboard sends
- [x] 3.2 By hand on an Android emulator, with Gboard on the screen, with the change and without it
