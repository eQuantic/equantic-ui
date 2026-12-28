# Proposal

Closes #2398, a sub-issue of #2328. A server formats a culture as .NET ships it, whatever account it runs under.

## Why

ASP.NET builds an app's cultures with the regional settings of the account by default (`CultureInfoUseUserOverride` is `true`). On Windows, the culture named like the account's own then takes Windows' data for it, even when nobody changed a setting, and that data is not .NET's. In pt-BR it says two decimal digits where .NET says three, and no words for AM and PM.

Two things follow for a server whose account is in a culture its app serves:
- every page in that culture carries the format data in its document, about 9 KB, uncompressed and not cached, since the culture's file (#2292) is .NET's own;
- the same app writes different text on two servers.

The owner chose the first of the two options in #2398: the account's settings are left out unless an app asks for them.

## Prior art

- **ASP.NET** has the option, and its default is the account's settings. `UseRequestLocalization(o => …)`, the overload almost every app and this SDK's own template use, builds its options on the spot and reads none registered with the services, so no default the SDK registers can reach it.
- **.NET** marks every culture that took the account's settings (`CultureInfo.UseUserOverride`), which is how they are known here.
- **Flutter** formats from the `intl` package's own data in every environment. A device's regional overrides reach an app only through a plugin.
- **Blazor** uses ASP.NET's middleware as it is, so a server-rendered page there does follow the account.

## What Changes

- **Every endpoint the SDK maps** runs in the request's culture with .NET's own formats: pages, Server Actions, uploads and events. A culture that took the account's settings is served as .NET's culture of its name.
- **A culture the app changed stays as the app wrote it**, whichever way it was built.
- **`UIOptions.ServerAccountFormats`** gives the account's formats back, off by default, and `Eq:UI:ServerAccountFormats` in configuration.

## Capabilities

### Modified Capabilities

- `page-culture`: a server formats a culture the same under any account.

## Impact

- **Public surface:** `UIOptions.ServerAccountFormats` is new, and nothing goes.
- **Behaviour:** a server on Windows whose account is in a culture it serves writes that culture as .NET ships it. An app that relied on the account's settings sets the switch.
- **Not reached:** what the app runs outside the SDK's endpoints (its own controllers and minimal APIs) stays ASP.NET's.
- **Principles:** the SDK resolves the platform's detail itself, and the developer states a simple setting only when they want the other answer.
