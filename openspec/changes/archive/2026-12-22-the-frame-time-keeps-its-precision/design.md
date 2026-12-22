# Design

## Prior art

- **Flutter** hands a frame its time as a `Duration`, a 64-bit count of microseconds (`Ticker` and `SchedulerBinding.currentFrameTimeStamp`), and each controller takes the elapsed time in `double` seconds from its own start (`ticker.dart`, `animation_controller.dart`).
- **.NET MAUI** adds up each animation's own elapsed time in `double`, from an `int` tick count (`Animation.cs`, `AnimationManager.cs`).
- **Blazor** has no frame clock.

Neither lets a time since the start lose its precision. `ValueAnimation` and `GestureRouter` here already run in `double`, and were handed a time that had lost it.

## Decisions

### 1. The time is a `double`, and a difference may be a `float`

A `double` of milliseconds holds a microsecond for 285 years. What a clock computes with, the time since a track started, is small, so it is subtracted in `double` and narrowed after, and every curve, duration and velocity stays as it is.

Rejected: **counting the time from the last idle moment**, which keeps a `float` small. A loop or a ticker leaves no idle moment, and every clock that remembers a start would need to be moved at each new origin.

Rejected: **a `TimeSpan`**. It is Flutter's answer, and every reader here computes in milliseconds and would convert at each use. `PointerEvent` already carries its time as a `double` of milliseconds.

### 2. A test reads the shells' source

A `float` passed for a `double` compiles without a word, so a new shell could narrow the time again and nothing would say so. The test names the line that does.

## Risks

- **`FrameTick.TimeMs` breaks an app that stores it in a `float`.** The compiler names the line, and the fix is the type.
