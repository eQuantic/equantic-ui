## MODIFIED Requirements

### Requirement: The GTM installer waits for consent and follows every answer

Unless the app sets `RequireConsent` to `false`, the installer SHALL declare every Consent Mode signal `denied` by
default, SHALL load the container on the first grant and turn on `analytics_storage` alone, or the signals
the app named with `ConsentGrants`, and SHALL turn every signal back to `denied` on a denial. With
`RequireConsent` at `false` it SHALL load the container on every page.

#### Scenario: A plain UseGtm

- **WHEN** an app says `UseGtm("GTM-…")` and nothing else
- **THEN** the container is fetched only on a granted answer, and a grant turns on `analytics_storage`
  while the three advertising signals stay `denied`

#### Scenario: An app that asks nothing

- **WHEN** an app sets `RequireConsent` to `false`
- **THEN** the container loads on every page and no consent default is declared

#### Scenario: A denial after a grant

- **WHEN** a visitor who granted then denies, on the same page
- **THEN** every Consent Mode signal is updated to `denied`

#### Scenario: A grant that covers advertising too

- **WHEN** an app sets `ConsentGrants` to `GtmConsentSignals.All` and the visitor grants
- **THEN** all four signals are updated to `granted`
