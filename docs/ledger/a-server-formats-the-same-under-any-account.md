- **2026-12-28 · A server formats a culture the same under any account**: ASP.NET builds an app's cultures with the server
  account's regional settings, and on Windows the account's own culture takes Windows' data for it, which is not .NET's: in
  pt-BR two decimal digits for .NET's three, and no words for AM and PM. A server in such an account wrote every page of that
  culture with its format data inline, about 9 KB, and formatted unlike any other. The overload almost every app uses reads
  no default an SDK could register, so the culture is put right where the SDK takes a request, for pages, Server Actions,
  uploads and events alike. A culture the app changed stays as the app wrote it, and `ServerAccountFormats` gives the
  account's formats back, at the owner's choice. The suite passes whole on a pt-BR account now, with no setting of its own
  ([#2398](https://github.com/eQuantic/equantic-ui/issues/2398)). Proposed and archived through OpenSpec
  (`openspec/specs/page-culture`).
