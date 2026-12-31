# Real-time 3D: a scene that moves every frame, on the web and on Photon

The epic is [#3201](https://github.com/eQuantic/equantic-ui/issues/3201), and its bar is a complete racing game for the
browser, written once in C# and drawn the same by the browser and by Photon. The vocabulary, the prior art and the
fences the epic lifts are written here by [#3219](https://github.com/eQuantic/equantic-ui/issues/3219). This page opens
with what had to be known before them: whether an app's simulation can be C# at all in a browser.

## 1. What a game's arithmetic costs (#3213, 2026-12-27)

**It can.** The physics of 21 vehicles takes at most 1.3% of a frame at 60 frames a second, and the sound of an engine
at most 1.2% of the time it lasts, in the slowest browser and the slowest way of writing them.

The kernels are a vehicle on four springs with tyre forces and an engine's sound at 48,000 samples a second, written for
this measurement ([`benchmarks/arithmetic`](../benchmarks/arithmetic/README.md)). Before any time is reported, the C#
that `eqc` compiled and the JavaScript written by hand must answer the same double, bit for bit, in each browser.

| Kernel | .NET | Chrome: eqc | typed arrays | by hand | Firefox: eqc | typed arrays | by hand | WebKit: eqc | typed arrays | by hand |
|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| 20 vehicles at 240 Hz, vectors | 0.27 | 0.82 | 0.81 | 0.72 | 2.17 | 2.14 | 1.60 | 0.36 | 0.37 | 0.35 |
| the same in `float` | 0.23 | 1.63 | 1.62 | | 2.49 | 2.45 | | 0.56 | 0.55 | |
| 1 vehicle at 480 Hz, vectors | 0.32 | 0.80 | 0.78 | 0.71 | 2.12 | 2.10 | 1.58 | 0.40 | 0.40 | 0.38 |
| 20 vehicles at 240 Hz, loose numbers | 0.24 | 0.48 | 0.48 | 0.37 | 0.56 | 0.56 | 0.36 | 0.33 | 0.33 | 0.29 |
| the same in `float` | 0.19 | 0.76 | 0.76 | | 0.63 | 0.61 | | 0.40 | 0.41 | |
| 1 vehicle at 480 Hz, loose numbers | 0.30 | 0.49 | 0.48 | 0.37 | 0.58 | 0.57 | 0.38 | 0.35 | 0.38 | 0.34 |
| the engine's sound | 0.09% | 0.52% | 0.52% | 0.13% | 0.87% | 0.83% | 0.33% | 0.34% | 0.34% | 0.10% |
| the same in `float` | 0.08% | 0.78% | 0.77% | | 1.15% | 1.12% | | 0.42% | 0.42% | |

A vehicle's figure is microseconds for one vehicle and one step. The sound's is the share of the time it lasts. Both are
medians of 7 rounds. The machine is an Apple M4 Pro on macOS 27.3 with other work running (a load average of 18 over its
14 cores), with .NET 10.0.9, Chrome 159 with no window, Playwright's Firefox 146 and the system's WebKit, the engine
Safari runs, in a view of its own and not in Safari. The raw numbers are in
[`results/2026-12-27.json`](../benchmarks/arithmetic/results/2026-12-27.json). A run on a person's machine is
exploratory, by the benchmarks' own rule.

A frame at 60 Hz holds 88 of those steps, 20 vehicles four times and one eight times. That is 0.19 ms of its 16.7 in
Firefox with vectors, and 0.22 in `float`.

### What it decides

1. **[#1628](https://github.com/eQuantic/equantic-ui/issues/1628) does not come before the rest.** With every array of
   numbers a typed array, the kernels take from 5% less to 6% more, where `eqc` was up to 4 times the JavaScript by hand.
   An engine already keeps an array of doubles as doubles. Its other reason stands and is not measured here: a mesh's
   buffer handed to the GPU without a copy.
2. **A simulation computes in `double` on the web.** `float` costs 1.1 to 2 times as much in a browser, which rounds at
   each operation, and saves 9 to 21% in .NET. `float` is for what the GPU reads.
3. **What separated `eqc` from the hand was how a loop is written**, and
   [#3249](https://github.com/eQuantic/equantic-ui/issues/3249) changed it. The sound cost 2.7 to 3.9 times the hand's. Two
   shapes carried most of it: `array[i] += v` on a field's array was a function made and called for each element, and a field
   was declared with no value, which Chrome then stored as an object for each number. What it costs now is
   [below](#what-3249-changed-2026-12-30), and every app gains from it.
4. **A vector is an object in JavaScript, and Firefox charges for it.** The vehicle written with `Vec3` takes 3.9 times
   the one in loose numbers there, 1.7 in Chrome and 1.1 in WebKit. By hand the ratios are close to those (4.4, 1.9 and
   1.2), so it is the cost of the objects and not of the compiler. The budget holds it at this size. A loop over
   thousands of points a frame is written in loose numbers, and #3219 decides what the vocabulary offers for one.

### What #3249 changed (2026-12-30)

The C# of a loop over numbers now takes at most 15% more than the JavaScript by hand, at the median, in each browser. Each figure
is `eqc`'s time over the hand's in the same run: before, and now the median of four runs with the lowest and the highest.

| Kernel | Chrome: before | now | Firefox: before | now | WebKit: before | now |
|---|--:|--:|--:|--:|--:|--:|
| 20 vehicles at 240 Hz, loose numbers | 1.31 | 1.10 (1.02 to 1.10) | 1.56 | 1.00 (0.69 to 1.94) | 1.12 | 1.02 (1.02 to 1.05) |
| 1 vehicle at 480 Hz, loose numbers | 1.32 | 1.08 (1.04 to 1.13) | 1.56 | 1.14 (0.99 to 1.22) | 1.04 | 0.97 (0.94 to 1.00) |
| the engine's sound | 3.94 | 1.00 (0.94 to 1.02) | 2.67 | 1.09 (0.69 to 1.28) | 3.42 | 1.15 (1.11 to 1.25) |

The machine was busier than on the 27th (a load average of 84 to 163 as each run started), so its times are not compared with
that day's, and a burst of that load reached Firefox in two of the four runs, the hand's cells too. The four are in
[`results/`](../benchmarks/arithmetic/results), named `2026-12-30-1` to `-4`.

**What is left in Firefox is mostly C#'s check of a position.** The sound was measured apart from the rest, in slices of some 35
ms that alternate with the hand's so that a burst reaches both, and it takes 1.10 to 1.13 times the hand's in four runs. With the
checks taken out by hand it takes 1.04 to 1.06. The hand checks nothing: it writes past an array in silence, where C# refuses. The
remaining 3 to 6 points are a constant read through its class, the settling of the noise's number and the typed arrays.

### What it does not say

- **A phone.** Nothing here ran on one. The margin is about 75 times in the worst cell.
- **#1627**, the editor's kernels over a million vertices, is not measured yet, so these figures have nothing beside them.
- **A whole game**: collisions, the other drivers' decisions and the drawing are on top of these.
- **When memory is collected.** A median hides the pause that the vectors' objects cost once in a while.
- **The sound on its own thread**, where a browser asks for it 128 samples at a time ([#3242](https://github.com/eQuantic/equantic-ui/issues/3242)).
