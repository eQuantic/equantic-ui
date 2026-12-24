## ADDED Requirements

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
