# The code editor, beside Monaco and CodeMirror 6

> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. What is compared, what is on in each editor and the fairness rules are in [README.md](README.md).
>
> No run has been published yet: every value below is ‹pending›, and the first published run replaces each of them.

## This run

|  |  |
|---|---|
| Run | ‹pending› |
| Date | ‹pending› |
| eQuantic.UI commit | ‹pending› |
| Release | ‹pending› |
| Mode | ‹pending› |
| Rounds | ‹pending› |
| Seed | ‹pending› |
| Machine | ‹pending› |
| States compared before it, in each editor | ‹pending› |

## The three

The least figure of each row is in bold, whoever has it, and less is better in all 50. Where the three are written alike, none is. A bold figure says which is least and not that a person would feel the difference.

| Editor | Version | Rows where it has the least |
|---|---|---|
| eQuantic.UI | ‹pending› | ‹pending› |
| Monaco | ‹pending› | ‹pending› |
| CodeMirror 6 | ‹pending› | ‹pending› |

## Bytes on the wire until a key writes

Every response the browser downloaded until the first key that wrote, headers included and compressed as the server sent it: the page, its scripts and the file. Cold is with nothing cached, warm is the same page again. On a weak 4G (1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU).

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| 1,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| 1,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| 20,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| 20,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| 100,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| 100,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |

## Opening a file on a weak 4G

From the navigation to the frame that drew the file's first line, and to the frame that drew the first key that wrote. A person presses keys from the first moment: the harness does too, every 25 ms.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| First line: 1,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First line: 1,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| First line: 20,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First line: 20,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| First line: 100,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First line: 100,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| First key: 1,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First key: 1,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| First key: 20,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First key: 20,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |
| First key: 100,000 lines, cold | ‹pending› | ‹pending› | ‹pending› |
| First key: 100,000 lines, warm | ‹pending› | ‹pending› | ‹pending› |

## Opening a file with no network in the way

The same, cold, on this machine's own network and with its whole CPU: what is left is the editor's own work.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| First line: 1,000 lines | ‹pending› | ‹pending› | ‹pending› |
| First line: 20,000 lines | ‹pending› | ‹pending› | ‹pending› |
| First line: 100,000 lines | ‹pending› | ‹pending› | ‹pending› |
| First key: 1,000 lines | ‹pending› | ‹pending› | ‹pending› |
| First key: 20,000 lines | ‹pending› | ‹pending› | ‹pending› |
| First key: 100,000 lines | ‹pending› | ‹pending› | ‹pending› |

## Typing in the middle of a file

From the key to the frame that shows it. A frame is 16.7 ms wide and hides what happens inside it, so the main thread's own time per key is beside it, less what the same frames cost with no key.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| A key shown, median: 1,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, median: 20,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, median: 100,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, median: a line of 9,900 characters | ‹pending› | ‹pending› | ‹pending› |
| A key shown, median: a file in Chinese | ‹pending› | ‹pending› | ‹pending› |
| A key shown, p95: 1,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, p95: 20,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, p95: 100,000 lines | ‹pending› | ‹pending› | ‹pending› |
| A key shown, p95: a line of 9,900 characters | ‹pending› | ‹pending› | ‹pending› |
| A key shown, p95: a file in Chinese | ‹pending› | ‹pending› | ‹pending› |
| The main thread's time per key: 1,000 lines | ‹pending› | ‹pending› | ‹pending› |
| The main thread's time per key: 20,000 lines | ‹pending› | ‹pending› | ‹pending› |
| The main thread's time per key: 100,000 lines | ‹pending› | ‹pending› | ‹pending› |
| The main thread's time per key: a line of 9,900 characters | ‹pending› | ‹pending› | ‹pending› |
| The main thread's time per key: a file in Chinese | ‹pending› | ‹pending› | ‹pending› |

## Scrolling 100,000 lines

The wheel takes the text 12,000 pixels at 6,000 a second. One turn of it goes further in one editor than in another, so each is turned as much as takes the three as far, as fast. A late frame took more than 25 ms, so it missed a refresh. A hole is a frame with no line of code over some point of the middle of the view.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| A frame, median | ‹pending› | ‹pending› | ‹pending› |
| A frame, p95 | ‹pending› | ‹pending› | ‹pending› |
| Late frames | ‹pending› | ‹pending› | ‹pending› |
| Frames with a hole | ‹pending› | ‹pending› | ‹pending› |

## Edits that reach many lines, in 20,000 lines

From the gesture to the frame that shows what it leaves in the view. Each starts from what the one above it left.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| A key at 100 carets | ‹pending› | ‹pending› | ‹pending› |
| The undo of what 100 carets typed | ‹pending› | ‹pending› | ‹pending› |
| Every match replaced | ‹pending› | ‹pending› | ‹pending› |
| The undo of that | ‹pending› | ‹pending› | ‹pending› |
| The jump to the last line | ‹pending› | ‹pending› | ‹pending› |

## Memory

The page's JS heap after a garbage collection, with 20,000 lines. A worker has a heap of its own, which this does not count, and Monaco's page has one.

|  | eQuantic.UI | Monaco | CodeMirror 6 |
|---|---|---|---|
| With the file open | ‹pending› | ‹pending› | ‹pending› |
| After the editor closed | ‹pending› | ‹pending› | ‹pending› |

## What this does not say

- It is Chromium, headless, on one machine, with an emulated network and CPU where the section says so.
- Monaco and CodeMirror have been in production for years. eQuantic.UI's editor is a preview and lacks some of what they do, line wrapping for one. [README.md](README.md) has the table.
- eQuantic.UI's page draws the file's first lines on the server, which the other two do not do. Its first line on a slow network is that, and not a faster editor.
- The keys come 60 ms apart with no pause. Nothing here measures accessibility, input methods or a phone.

## History

| Run | Date | Commit | Release | Raw data |
|---|---|---|---|---|
| ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
