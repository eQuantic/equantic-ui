# deep-links Specification

## Purpose
What a declared URL scheme writes on each system, what `IDeepLinks.Launch` answers and who hears a
link on a phone, and how what an iPhone app declares reaches its `Info.plist`.

## Requirements

### Requirement: One declared scheme opens the app on every system

A scheme an app declares with `builder.Bundle.UrlScheme` SHALL be written where each system reads
it: the Mac's bundle, the iOS app's `Info.plist` as a URL type named by the app's identifier, and the
Android launcher activity as a filter for VIEW with the DEFAULT and BROWSABLE categories. An app that
declares none SHALL get none.

#### Scenario: The Android launcher

- **WHEN** an app declares `acme`, `Acme-Beta` and `acme` again
- **THEN** the launcher the generator writes carries one filter with the schemes `acme` and
  `acme-beta`, in that order

#### Scenario: No scheme

- **WHEN** an app declares no scheme
- **THEN** the launcher carries no filter for links

#### Scenario: The iOS partial manifest

- **WHEN** the manifest is written for an assembly that declares two schemes and no capability
- **THEN** it carries one `CFBundleURLTypes` entry with both schemes, named by the identifier given

#### Scenario: A scheme the app did not declare

- **WHEN** a link on an undeclared scheme is opened on the Android emulator
- **THEN** the system resolves it to nothing

#### Scenario: An intent aimed at the launcher by name

- **WHEN** another sender aims a VIEW intent at the exported launcher by name, with a URL on a scheme
  the app did not declare, with the app running and again with it stopped
- **THEN** no subscriber hears it, and `Launch` is null for the start it caused

### Requirement: A phone tells the app what it was started with

On a phone `IDeepLinks.Launch` SHALL answer the URL the app was started with, readable when the first
tree is built, and `null` for an app started normally, whatever arrives later. A URL that arrives
while the app runs SHALL be delivered to its subscribers and SHALL NOT become `Launch`. Each start
SHALL replace the answer.

#### Scenario: Started normally

- **WHEN** a relay is told the app was started with nothing, and is then offered a URL
- **THEN** a subscriber hears the URL and `Launch` is null

#### Scenario: Started again

- **WHEN** a relay is told the app was started with a URL, then with nothing, then with another URL
- **THEN** `Launch` answers the first, then null, then the third

#### Scenario: Started by a link on a device

- **WHEN** a link on a declared scheme is opened with the app not running, on the Android emulator
  and on the iOS simulator
- **THEN** the root component's constructor reads that URL from `Launch`

#### Scenario: A link while the app runs on a device

- **WHEN** a link is opened while the app runs, on the Android emulator and on the iOS simulator
- **THEN** a subscriber hears it, `Launch` is unchanged, and on Android there is still one activity
  in the same process

#### Scenario: A return after the system took the process

- **WHEN** an app started by a link is sent home, its process is killed, and the app is opened again
- **THEN** `Launch` is null: the person opened the app, not the link again

#### Scenario: A re-creation in a live process

- **WHEN** an app started by a link has its activity re-created in the same process (the font size
  changes)
- **THEN** the new tree reads the same `Launch`, and no subscriber is told of a new link

### Requirement: The Android launcher of an app that links open is a single task

The launcher activity the generator writes SHALL be a single task when the app declares a scheme, and
SHALL keep Android's own launch mode when it declares none.

#### Scenario: The launcher's launch mode

- **WHEN** the generator writes the launcher for an app with a scheme, and for one with none
- **THEN** the first declares the single-task launch mode and the second declares no launch mode

### Requirement: A tree is taken down with its surface

A host SHALL be able to take its tree down, telling every component that mounted that it left, once.
The Android shell SHALL do so when an activity is destroyed, and for the activity before it when a
new one is created first, so that a link is heard once, by the tree that is alive.

#### Scenario: A host unmounted

- **WHEN** a host that drew a root and a nested stateful component is unmounted, twice
- **THEN** each of the two is told it left, once

#### Scenario: A subscription the tree held

- **WHEN** a component subscribed to the relay in its mount, its host is unmounted, and a URL is
  offered
- **THEN** the component does not hear it

#### Scenario: A link after the activity before it ended

- **WHEN** an app is opened from its icon, left with Back, started again by a link, and handed a link
  while it runs, on the Android emulator
- **THEN** the link is heard once

### Requirement: What an iPhone app declares reaches its Info.plist

The partial manifest of what an app declares SHALL be written after the compiler and handed over
where the iOS SDK writes the final manifest, so that its keys are in the built `Info.plist`. Handing
it over SHALL NOT bring the compiler forward in the build. The file SHALL be rewritten only when what
it says changed, and with nothing declared a file from an earlier build SHALL be emptied, never
removed: the iOS SDK writes the final manifest again only when a file it merges is newer.

#### Scenario: The shape of the targets

- **WHEN** the SDK's targets are read
- **THEN** the manifest is written after `Compile` with no dependency on it, the early list of
  manifests is not touched, and the file is added to the late list before the final manifest is
  written

#### Scenario: An app with a resource file

- **WHEN** an iPhone app with a `.resx` is built from a clean tree
- **THEN** its assembly carries the resource, and its `Info.plist` carries what the app declared

#### Scenario: Written again with nothing changed

- **WHEN** the manifest is written twice for the same declarations
- **THEN** the second leaves the file's time as it was

#### Scenario: The sample's declared sentences

- **WHEN** the Wallet sample is built for the simulator from a clean tree
- **THEN** every key the SDK wrote from its declarations is in the built `Info.plist` with the same
  value

#### Scenario: Nothing declared any more

- **WHEN** the manifest is written for an assembly that declares nothing, over a file an earlier
  build left
- **THEN** the file is left empty, and is not written again while nothing is declared

### Requirement: Windows tells the app what it was started with

On Windows `IDeepLinks.Launch` SHALL answer the URL among the process's arguments when the process opens its window,
and null for an app started without one, whatever arrives later. A URL that a second instance forwards while the app
runs SHALL be delivered to its subscribers and SHALL NOT become `Launch`. A process whose launch URL an instance
already showing a window takes SHALL end without telling its own relay anything.

#### Scenario: Started normally

- **WHEN** the runner starts with no URL among its arguments, and a URL then arrives through `WM_COPYDATA`
- **THEN** a subscriber hears the URL and `Launch` is null

#### Scenario: Started by a link

- **WHEN** the runner starts with `acme://first` among its arguments, and `acme://later` then arrives
- **THEN** `Launch` answers `acme://first`

#### Scenario: The running instance takes the link

- **WHEN** an instance already showing a window takes the launch URL
- **THEN** this process ends and its relay has no launch

### Requirement: On Windows a link never waits on a window that does not answer

A process Windows starts with a link SHALL hand the link to the window the app already has open, and SHALL end when that
window took it. It SHALL wait for the window no longer than five seconds, and SHALL NOT wait for one Windows already calls
hung. When the window did not take the link, because it did not answer or because it refused it, the process SHALL open a
window of its own with that link as `Launch`, and SHALL say why in the log without the URL. The window SHALL answer that it
has the link before the app hears it, so that no link is opened twice.

The process SHALL mark what it hands over as the SDK's own link, and the window SHALL take only a message so marked. Any
other `WM_COPYDATA` SHALL be refused, SHALL NOT restore or raise the window and SHALL reach no handler.

#### Scenario: A window whose thread takes no messages

- **GIVEN** a window of the app's class whose thread is held by a wait that takes no message
- **WHEN** a process is started with a link
- **THEN** within five seconds it goes on to open its own window, `Launch` answers the link, and the log says that the open
  window does not answer, without the URL
- **AND** the held window never receives the link, though its thread takes messages again

#### Scenario: A window Windows already calls hung

- **GIVEN** a window of the app's class whose thread has taken no message for long enough that Windows calls it hung
- **WHEN** a process is started with a link
- **THEN** it goes on to open its own window at once, without waiting the five seconds, and the log says that the open
  window does not answer

#### Scenario: A window that refuses the link

- **GIVEN** a window of the app's class that answers that it did not take the link
- **WHEN** a process is started with a link
- **THEN** it opens its own window with that link, and the log says that the open window refused it, without the URL

#### Scenario: A message that is not a link from the SDK

- **GIVEN** a running window that is minimized
- **WHEN** another program sends it a `WM_COPYDATA` that does not carry the SDK's mark
- **THEN** the window answers that it did not take it, stays minimized, and the app hears nothing

#### Scenario: An app that is slow with a link

- **GIVEN** a running window whose app needs longer than five seconds to handle a link
- **WHEN** a process is started with a link
- **THEN** the window takes it, and the process ends while the app still handles it

#### Scenario: No window is open

- **WHEN** a process is started with a link and no window of the app is open
- **THEN** it opens its window with that link as `Launch`, and the log says nothing of a window

### Requirement: On Windows a window that takes a link comes to the front

A window that takes a link SHALL be restored when it was minimized, to the size it had, and SHALL be brought in front of
the other windows, before the app hears the link. The process that brings the link SHALL allow it to. The app SHALL write
nothing for it.

A file dialog the app opens SHALL be owned by the app's window, so that it stays above the window, which takes no input
until the dialog closes. A link taken while one is open SHALL bring the dialog to the front.

#### Scenario: A minimized app

- **GIVEN** a running app whose window is minimized
- **WHEN** a process is started with a link
- **THEN** the window is restored and in front when the app hears the link

#### Scenario: An app behind another window

- **GIVEN** a running app whose window is behind the browser
- **WHEN** a link into the app is clicked in the browser
- **THEN** the app's window is in front, at the place and the size it had

#### Scenario: A link while a file dialog is open

- **GIVEN** a running app with a file dialog open, behind the browser
- **WHEN** a link into the app is clicked in the browser
- **THEN** the dialog is in front, over the app's window
