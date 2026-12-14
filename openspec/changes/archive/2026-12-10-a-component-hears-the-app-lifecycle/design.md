# Design

## How Flutter solves it

`docs/FLUTTER-PARITY.md`, section 10, row `WidgetsBindingObserver`. Flutter's engine reports one state per platform
event, and `ServicesBinding` generates the transitions between the last state and the new one, in the enum's order
(`detached`, `resumed`, `inactive`, `hidden`, `paused`), so an observer hears `inactive` and `hidden` on the way to
`paused` whichever event the platform sent. `AppLifecycleListener` adds callbacks per transition over the same
stream. Each embedder reads its own facts:

- the web: `visibilitychange` (hidden or not), the window's `focus` and `blur` (inactive or resumed), and
  `beforeunload` (detached);
- Windows: the window shown, minimized (hidden), focused (resumed or inactive) and destroyed;
- Android: `onResume` (resumed), `onPause` (inactive), `onStop` (paused), `onDestroy` (detached).

## Decisions

### A capability with a stream, not a node

`IAppLifecycle` is a capability, as `INetworkStatus` is: `Current` answers now, `Subscribe` returns an
`IDisposable` that ends where the component does (subscribe in `OnMount`, dispose in `OnUnmount`). The lifecycle
is the app's, not a node's, and every app-wide answer in the vocabulary already has this shape, resolved by
interface name on the web and from the container on Photon. A node around a child (the capability idiom of
`Pressable`) was the alternative: it would tie the subscription to a subtree, which is what `OnMount` already
does, and add a second way to hear the same thing.

### One relay, one walk

`AppLifecycleRelay` owns the walk and the fan-out, as `DeepLinkRelay` owns the deep links' buffering: a shell says
where the app is, and the relay decides what is heard. The web's twin is the same class in TypeScript, exported
because every Primitives class is, and `app-lifecycle.fixture.json`, written from the C# relay for every pair of
states, holds the twin to the same walk.

### One step past Flutter: from `Detached`, straight in

From `detached`, Flutter walks up: an app started behind another window hears `resumed`, `inactive`, `hidden`. A
component that starts its work on `resumed` starts it for a screen nobody saw. Here the app enters the state
reported and nothing before it. Every other walk is Flutter's.

### The relay's first state is `Detached`

Before the first report the app has no view, which is what `detached` means. The web reports at once, when the
capability is resolved; Windows when the window first shows; Android at `OnStart`.

### Windows reads three facts together

`WindowLifecycle` keeps whether the window is shown, minimized and active, and reports what they add up to: hidden
while not shown or minimized, resumed while active, inactive otherwise. Nothing is reported before the window first
shows, and an activation that arrives first is remembered. A window minimized while active is heard as inactive,
then hidden, whichever of its two messages comes first, because the relay walks.

### Android reports from the activity's callbacks

`OnStart` is in view without the focus (inactive), `OnResume` in front, `OnPause` inactive again, `OnStop` the
background (paused, through hidden), `OnDestroy` detached, said before the tree is unmounted so a component hears
it. The relay is the process's, as the deep links' is: Android keeps the process when an activity goes, and the
next activity reports into the same relay.

### The server answers `Resumed`

As `INetworkStatus` answers online there: the markup is rendered to be seen, and a page that drew its paused face
on the server would send it to every crawler. The browser reads the real state when it hydrates.

### The Apple shells, later

The macOS shell observes no `NSApplication` notification today, and the iOS shell's scene delegate pauses its
display link without a lifecycle. Both are written and proved on a Mac. Until then they register nothing, so
`GetService<IAppLifecycle>()` answers `null` there, and the parity row says so; its pin fails the day the iOS shell
reports, so the row moves with it.

## Not reproduced

Flutter's `onExitRequested`, a close the app can refuse, is a decision of its own (what a refused close is on a
phone, where nothing asks), and stays out of this change.
