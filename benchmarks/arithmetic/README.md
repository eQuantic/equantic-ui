# A game's arithmetic, measured

What it costs an app to compute in C# in a browser, every frame and every sample. The kernels are what a racing game
computes: a vehicle on four springs with tyre forces, 20 of them at 240 steps a second or one at 480, and an engine's
sound synthesized at 48,000 samples a second. Each is measured in .NET, as `eqc` writes it for the browser, and in
JavaScript written by hand. What the numbers decided is in
[`docs/REALTIME3D-PLAN.md`](../../docs/REALTIME3D-PLAN.md).

```bash
python3 benchmarks/arithmetic/measure.py --out benchmarks/arithmetic/results/<date>.json
```

It builds the app, measures one engine at a time and takes about two minutes. It needs Google Chrome, the Firefox that
Playwright installs, and macOS for WebKit. `--browsers chrome` measures one of them.

## What is measured

| Kernel | What it is |
|---|---|
| `vectors` | The vehicle written with `Vec3` and a quaternion, both record structs: an object for each value in JavaScript. |
| `flat` | The same vehicle and the same sums in loose numbers, as a hand would write it for speed. |
| `voice` | The engine: a pulse for each cylinder, noise, five filters and two delay lines, in blocks of 128 samples. |
| `…-float` | The same kernel in `float`, which the browser rounds at each operation. |
| `…-one` | One vehicle at 480 steps a second, over as many steps as the 20 run together. |

In a browser each is measured three times, in a frame of its own: the module `eqc` wrote, the same module with its
arrays of numbers rewritten as typed arrays (what [#1628](https://github.com/eQuantic/equantic-ui/issues/1628) would
write), and `wwwroot/by-hand.js`. What is written by hand checks no position of an array, which C# does and so `eqc` does.

## What makes a figure count

- **Both sides answer the same, or no time is reported.** In one browser the three must answer the same double, bit
  for bit. .NET must answer it within what the sines of two libraries differ by.
- **The typed arrays are counted**, so a cell that says it holds them does.
- **A hidden page is refused.** A browser runs one at a slower pace: WebKit took 141 ms for what takes it 15.
- **Nothing is kept between runs.** A module's address is immutable, so a browser that kept one would measure the
  module as it was.
- **Several runs make one round**, because WebKit's and Firefox's clocks move a whole millisecond at a time.

- **On a busy machine, several runs and their ratios.** A burst of other work slows one cell and not the next, so what is
  compared is `eqc`'s time over the hand's in the same run, and every run made is recorded: `<date>-1.json`, `-2` and on.

These runs are on a person's machine, so by this folder's own rule they are exploratory. WebKit is the system's, the
engine Safari runs, in a view outside every screen, and not Safari itself.

## The files

`Kernels/` is written by hand. `Singles/` is its copy in `float`, written by `singles.py`, which `measure.py` runs
first. `wwwroot/plan.json` says how much of each kernel runs, for .NET and the browsers alike. `webkit.swift` is the view.
