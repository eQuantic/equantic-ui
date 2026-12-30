# Tasks

- [x] 1.1 `ServedCulture` serves a culture that took the account's settings as .NET's own, unless the app changed it. Verify: `ServedCultureTests`, asked in the account's own culture, over the overload the template writes. On a Windows account in pt-BR the page and the Server Action fail without it, and a changed culture fails with the app's changes ignored.
- [x] 1.2 Every endpoint the SDK maps runs in it. Verify: the same tests list every endpoint of an app with pages, actions, uploads and events, and name one mapped without it.
- [x] 1.3 `UIOptions.ServerAccountFormats` and `Eq:UI:ServerAccountFormats`. Verify: the same tests, and the options' own rule (`TheOptionsFollowOneRuleTests`).
- [x] 1.4 `CultureBridgeTests` drops the setting #2386 added so its cases passed on a pt-BR account. Verify: the whole `eQuantic.UI.Server.Tests` passes on such an account.
- [x] 2.1 The wiki's Localization page in its five languages, and Upgrading in the two it is written in, under the mark of 0.3.0-preview.4. The ledger's entry.
