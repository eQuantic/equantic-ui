# sdk-strings Specification

## Purpose
The SDK's own user-facing strings, every built-in label a component shows or announces: read through `SdkStrings` from `SdkResources` and its culture catalogs, by .NET's fallback on every target, in the languages the SDK ships.

## Requirements

### Requirement: The SDK's own strings speak every culture its catalogs reach

The SDK's built-in strings SHALL be read from `SdkResources` and its culture catalogs through .NET's
own fallback, a culture before its parent and the neutral catalog last, on the server, on native and
in the browser alike. The SDK SHALL ship a neutral `pt` catalog in European Portuguese beside its
`pt-BR` one, so that every Portuguese culture but Brazil's reads Portuguese. Every catalog SHALL hold
each key of the neutral catalog and no other, with the same placeholders, and this repository's test suite SHALL fail when one does not.

#### Scenario: An app in European Portuguese

- **WHEN** a page in `pt-PT` shows a `FileUpload`
- **THEN** it reads "Escolher ficheiros", on the server and in the browser, where it read "Choose files"

#### Scenario: Brazil keeps its own

- **WHEN** a page in `pt-BR` shows the same component
- **THEN** it reads "Escolher arquivos"

#### Scenario: A translation short of a key

- **WHEN** a catalog of the SDK lacks a key the neutral catalog has
- **THEN** `SdkStringsLocalizationTests` fails, naming the culture and the key

### Requirement: A pager's steps and pages are named in the reader's language

`Pagination` SHALL take its previous and next steps and each page's accessible name from `SdkStrings`, in the
UI culture, as every other label of the SDK does.

#### Scenario: A pager in Brazilian Portuguese

- **WHEN** a `Pagination` of five pages on its second is built with the UI culture pt-BR
- **THEN** its steps read "Anterior" and "Próxima", and its second page is named "Página 2", where they
  read "Previous", "Next" and "Page 2" in every culture

### Requirement: Every app's catalogues carry the SDK's strings whole

A build of a web app SHALL write into its culture catalogues every string of `SdkResources`, in every culture the SDK
ships, whether or not the app has text of its own: the reads are in the runtime, which another build made, so no page of
the app says which of them it needs. The build SHALL read them from the resx files the SDK hands it, which
`eQuantic.UI.Components` ships, and SHALL compile nothing of the library for them. In a culture the app is written in and
the SDK is not, they SHALL be the SDK's own fallback's. A build that is handed a folder with no strings in it SHALL fail,
naming the folder.

#### Scenario: An app with no text of its own

- **WHEN** an app that authored no `.resx` is built
- **THEN** its catalogues are `neutral`, `es`, `pt` and `pt-BR`, each with every key of `SdkResources` in its language

#### Scenario: An app written in a culture the SDK is not

- **WHEN** an app with a `Strings.fr.resx` is built
- **THEN** its `fr` catalogue holds the app's French, and the SDK's strings as the neutral catalogue has them

#### Scenario: A package that lost its strings

- **WHEN** the folder the SDK hands holds no `.resx`
- **THEN** the build fails, naming the folder
