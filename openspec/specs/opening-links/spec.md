# opening-links Specification

## Purpose
What handing a link to the system answers on every Photon shell, the rule applied before the
platform is asked, and what a phone's build writes so that asking whether something opens a link
tells the truth.

## Requirements

### Requirement: Every Photon shell opens a link through one contract

Every Photon shell (macOS, Windows, iOS, Android) SHALL register an `IUrlLauncher`, whose
`OpenUrlAsync(url)` hands an absolute URL to whatever the system says claims its scheme and answers
whether the system took it, and whose `CanOpen(url)` answers whether something claims it without
acting. `IWorkspace` SHALL carry only the doors for a file.

#### Scenario: A phone opens what its apps claim

- **WHEN** the Android emulator's app opens `tel:`, `sms:`, `mailto:`, `geo:` and `https:` links its
  `Program.cs` opens
- **THEN** each answers true and brings the dialer, the messages app, the mail app, the map app and
  the browser to the front

#### Scenario: Nothing claims the scheme

- **WHEN** an app opens a scheme its policy allows and no installed app claims
- **THEN** the answer is false and the app stays in front

#### Scenario: The query form on a Mac

- **WHEN** `CanOpen` is asked about `https` and about a scheme nothing claims, both allowed
- **THEN** it answers true and false, and nothing is shown on the screen

### Requirement: The rule before the platform is the same on every shell

Before a system is asked, a launcher SHALL throw for a null or relative URL, SHALL answer false for
a scheme the app's `OpenUrlPolicy` does not hand over without asking the system, logging the scheme
and the line that would open it, and SHALL hand the system the URL's absolute form. `CanOpen` SHALL
apply the same policy and log nothing.

#### Scenario: A scheme the app does not open

- **WHEN** an app whose policy is the web's opens `tel:+351000000000`
- **THEN** the answer is false, the system is never asked, and one warning names
  `builder.Workspace.Opens("tel")`

#### Scenario: The question applies the same policy

- **WHEN** an app that opens `mailto` asks `CanOpen` about a `mailto:` and a `tel:` link
- **THEN** only the `mailto:` link reaches the system, and nothing is logged

#### Scenario: The caller's mistake

- **WHEN** a relative URL or null is handed to either method
- **THEN** it throws, and the system is never asked

#### Scenario: What reaches the system

- **WHEN** `https://acme.example/a b` is opened
- **THEN** the system is handed `https://acme.example/a%20b`

### Requirement: A phone's build lists the schemes the app may ask about

Each scheme a `builder.Workspace.Opens…` line opens, and each an `OpenUrlPolicy.Allowing(…)` in the
app's code widens by, SHALL be declared on the compiled assembly, once,
lower-cased, in ordinal order. The iOS partial manifest SHALL list those schemes and the app's own
under `LSApplicationQueriesSchemes`. An Android app SHALL carry a `queries` element with a VIEW intent
for `http`, `https`, `geo` (the map's, #916) and each opened scheme, merged into the manifest it ships, and an added or removed
line SHALL reach the next build's manifest.

#### Scenario: The declarations

- **WHEN** an app calls `OpensPhone().OpensMail()` and `Opens("Slack").OpensMessages().OpensMail()`
- **THEN** the assembly declares `mailto`, `slack`, `sms` and `tel`

#### Scenario: A policy the app registers itself

- **WHEN** an app registers `OpenUrlPolicy.Web.Allowing("slack").Allowing(["Teams", "zoommtg"])`
  itself, which the builder steps aside for
- **THEN** the assembly declares `slack`, `teams` and `zoommtg`, and the Android app's merged manifest
  lists them

#### Scenario: Every named door lists what it opens

- **WHEN** each public `Opens…` method of the workspace builder that takes no argument is called
- **THEN** the schemes the generator declares for that call are the ones the policy opens at run time

#### Scenario: An app that opens nothing more

- **WHEN** an Android app with no `Opens…` line is built
- **THEN** its merged manifest lists `http`, `https` and `geo`

#### Scenario: Without the list

- **WHEN** an Android app is built with the `queries` element left out
- **THEN** `CanOpen` answers false on the emulator for every scheme, `https` included, and with it
  answers true for each scheme an installed app claims

#### Scenario: Another app's scheme on an iPhone

- **WHEN** an iPhone app that opens `eqbench` asks `CanOpen` about it, with an app that claims it
  installed, on the iOS simulator
- **THEN** it answers true, where an app built without `LSApplicationQueriesSchemes` answers false

#### Scenario: A line added later

- **WHEN** `Opens("whatsapp")` is added to an Android app and it is built again
- **THEN** the merged manifest lists `whatsapp`, and lists it no more once the line is removed

### Requirement: A scheme a phone app opens is a constant

A scheme passed to `builder.Workspace.Opens(…)` or to `OpenUrlPolicy.Allowing(…)` that the build
cannot read SHALL be `EQ3007` at
that line when the compilation is an iOS or an Android app, and SHALL NOT be reported for a desktop
app. A name the builder refuses SHALL declare nothing.

#### Scenario: Built at run time on a phone

- **WHEN** an Android or an iOS app calls `Opens(scheme)` with a scheme read from its arguments
- **THEN** the build reports `EQ3007`, and the constant schemes beside it are still declared

#### Scenario: Built at run time on a desktop

- **WHEN** a desktop app calls the same line
- **THEN** nothing is reported

#### Scenario: A constant

- **WHEN** an iOS app calls `Opens(Chat)` with `const string Chat = "slack"`
- **THEN** nothing is reported and `slack` is declared

#### Scenario: .NET's own scheme names

- **WHEN** an iOS app calls `Opens(Uri.UriSchemeMailto)` and `Opens(Uri.UriSchemeHttps)`, which are
  `static readonly` and not `const`
- **THEN** nothing is reported and `https` and `mailto` are declared, and `Opens(Uri.UriSchemeFile)`
  declares nothing

#### Scenario: A call through a conditional access

- **WHEN** an app writes `builder.Workspace?.OpensMail()`, `builder.Bundle?.UrlScheme("acme")`,
  `builder.Capabilities?.UseCamera(…)` and `builder.Entitlements?.RequireNetworkClient()`
- **THEN** each is declared on the assembly as the same call through `.` is

### Requirement: Every Photon shell opens a place in the person's map

Every Photon shell (macOS, Windows, iOS, Android) SHALL register an `IMaps`.

- `SearchAsync(query)` SHALL open the person's map searching for the text, and `ShowAsync(latitude, longitude, label)`
  SHALL open it on the point, named by the label.
- Each SHALL hand the system the first of the shell's links that something claims, asked in the query form, and SHALL
  answer false, handing nothing, when nothing claims any. Windows' links are `bingmaps:` then Bing Maps' web page,
  Android's `geo:` then Google Maps' web page, and Apple's `https://maps.apple.com`.
- `IsAvailable` SHALL answer whether something claims one of the shell's links, opening nothing.
- A blank query SHALL throw `ArgumentException`. A latitude outside -90 to 90 or a longitude outside -180 to 180, NaN
  included, SHALL throw `ArgumentOutOfRangeException`. Either way the system SHALL never be asked.
- Coordinates SHALL be written in plain decimals with a point, in every culture, with no exponent and no negative zero.
- The links SHALL NOT pass the app's `OpenUrlPolicy`, and the app SHALL declare nothing for them.
- The server's render and the browser SHALL register an `IMaps` whose `IsAvailable` is false and whose calls answer
  false, so a page that takes one constructs there.

#### Scenario: A search on Android

- **WHEN** an app on the Android emulator calls `SearchAsync("Praça do Comércio, Lisboa")`
- **THEN** the system is handed `geo:0,0?q=Pra%C3%A7a%20do%20Com%C3%A9rcio%2C%20Lisboa`, the answer is true, and the
  map app comes to the front searching for it

#### Scenario: A point with a label on Windows

- **WHEN** an app on Windows with the Maps app calls `ShowAsync(38.7077, -9.1365, "Shop")`
- **THEN** the system is handed `bingmaps:?cp=38.7077~-9.1365&lvl=16&collection=point.38.7077_-9.1365_Shop`

#### Scenario: A device without the map app

- **WHEN** nothing claims `bingmaps` on a Windows where the browser claims `https`
- **THEN** the same point opens on Bing Maps' web page, and nothing is shown for the missing app

#### Scenario: A coordinate in a Portuguese culture

- **WHEN** the current culture is `pt-BR` and an Android app calls `ShowAsync(-23.5505, -46.6333)`
- **THEN** the system is handed `geo:-23.5505,-46.6333?q=-23.5505,-46.6333`

#### Scenario: The caller's mistake

- **WHEN** `SearchAsync("  ")` or `ShowAsync(91, 0)` is called
- **THEN** it throws, and the system is never asked

#### Scenario: A page that takes it on the web

- **WHEN** a page whose constructor takes `IMaps` is rendered on the server
- **THEN** it renders, `IsAvailable` is false, and both calls answer false

### Requirement: Windows sees the schemes an app from the Store claims

The Windows shell SHALL answer that something claims a scheme when Windows names either a command or an app id for its
protocol.

#### Scenario: The Maps app

- **WHEN** `CanOpen` is asked about a `bingmaps:` link the app's policy allows, on a Windows where the Maps app is
  installed for the person
- **THEN** it answers true, where asking for a command alone answered false
