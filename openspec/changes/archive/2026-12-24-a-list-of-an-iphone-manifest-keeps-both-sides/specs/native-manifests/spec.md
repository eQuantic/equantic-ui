## ADDED Requirements

### Requirement: A list two sides fill holds what both say

The iPhone's manifest SHALL hold, under `CFBundleURLTypes`, `LSApplicationQueriesSchemes` and
`UIRequiredDeviceCapabilities`, every entry the app declares in C# or the SDK writes, and every entry the app's own
`Info.plist` lists, each scheme and each word once. The entries of the app's file SHALL be as it wrote them. Where a
package's partial manifest fills a list, its entries SHALL count as .NET for iOS leaves them, which by default is in place of
the ones the app's file has in that list. The two sides SHALL be joined where the build runs on a Mac. What the device must have, written as a dictionary, SHALL hold each declared word as one
the device must have. The orientations the app's file lists SHALL replace the SDK's, whole. A key that holds a single value
SHALL have one answer: a fact stated by name wins over the app's file, and the app's file wins over the sentence declared
for a permission. A list one side alone fills SHALL be that side's. An edit of the app's own `Info.plist` SHALL reach the app on
the next build, with no clean one between them.

#### Scenario: A scheme declared beside a sign-in's

- **WHEN** an app's `Info.plist` lists `msauth.com.acme.app` under `CFBundleURLTypes` and its `Program.cs` states
  `builder.Bundle.UrlScheme("acme")`
- **THEN** the built `Info.plist` lists both, each once, and a link on `acme://` opens the app

#### Scenario: The schemes an app asks about

- **WHEN** an app's `Info.plist` lists `msauthv3` and `mailto` under `LSApplicationQueriesSchemes` and its `Program.cs`
  calls `builder.Workspace.OpensMail().OpensPhone()`
- **THEN** the built `Info.plist` lists `msauthv3`, `mailto` and `tel`, each once

#### Scenario: What the device must have

- **WHEN** an app's `Info.plist` lists `arm64` under `UIRequiredDeviceCapabilities`
- **THEN** the built `Info.plist` lists `arm64` and `metal`

#### Scenario: What the device must have, as a dictionary

- **WHEN** an app's `Info.plist` has a dictionary under `UIRequiredDeviceCapabilities` that says `nfc` is needed
- **THEN** the built `Info.plist` says that `nfc` and `metal` are needed

#### Scenario: The way the app turns

- **WHEN** an app's `Info.plist` lists a landscape orientation
- **THEN** the built `Info.plist` lists what the app's file does and nothing else

#### Scenario: The app's file stops listing its scheme

- **WHEN** an app that fills `CFBundleURLTypes` from both sides is built, the entry leaves its `Info.plist`, and the app is
  built again
- **THEN** the built `Info.plist` lists the declared scheme alone

### Requirement: A capability nobody is asked about needs no reason

`builder.Capabilities.UseNetworkStatus()` SHALL be `android.permission.ACCESS_NETWORK_STATE` in an Android app's manifest
and nothing in an Apple one, and SHALL NOT stop the app that calls it. A capability a system asks the user about SHALL
need a constant reason, and the generator SHALL refuse one that is missing, blank or built at run time with `EQ3003`. A
declaration SHALL be read by the parameters of its call, whatever the number and the order of its arguments. A constant of
the app's SHALL name its capability as the member of `DeviceCapability` does, and a capability chosen at run time SHALL be
refused with `EQ3003`, never left out without a word.

#### Scenario: The network's state

- **WHEN** an app writes `builder.Capabilities.UseNetworkStatus()`, or the general form with an empty reason
- **THEN** it builds and starts, Android's manifest asks for `ACCESS_NETWORK_STATE`, and an iPhone's has no key for it

#### Scenario: Named arguments

- **WHEN** an app writes `Use(reason: "Reads the code on your card.", capability: DeviceCapability.Camera)`
- **THEN** Android's manifest asks for `CAMERA`

#### Scenario: A reason that is not there

- **WHEN** an app writes `UseCamera("")` or `UseCamera(" ")`
- **THEN** the build fails with `EQ3003`, which says the reason for `Camera` is blank

#### Scenario: A capability in a constant

- **WHEN** an app writes `Use(Reader, "Reads the code on your card.")`, with `Reader` a constant of value
  `DeviceCapability.Camera`
- **THEN** Android's manifest asks for `CAMERA`

#### Scenario: A capability chosen at run time

- **WHEN** the capability handed to `Use` is known only at run time
- **THEN** the build fails with `EQ3003` at the line, which says so
