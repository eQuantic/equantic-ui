## MODIFIED Requirements

### Requirement: A page's server data loads before its first frame

`PumpPageAsync(page)` SHALL run the rounds the server runs: it SHALL call `PrefetchAsync` on every `IServerPrefetch`
component the tree reaches, the page included, one at a time and with the tester's services, SHALL build each for the
first time once it has loaded, and SHALL do the same for any component that build reaches, until a round reaches none;
then it SHALL draw the first frame. The instance that prefetched SHALL be the one the frame draws. A page still reaching
components to ask after ten rounds, the server's bound, SHALL fail with an exception naming them.

#### Scenario: A page that reads a service

- **WHEN** a page's prefetch reads `675617` from a service the test registered, and the test calls
  `PumpPageAsync`
- **THEN** the first frame reads `Downloads: 675617`

#### Scenario: A stateless component that loads, inside a page

- **WHEN** a page builds a new stateless component on every build, and that component's prefetch
  loads `Title stats`
- **THEN** the first frame reads `Title stats`, where rebuilding every component after the prefetch
  hands the position a fresh instance each round and never settles

#### Scenario: A component the data brings

- **WHEN** a page builds one prefetching card per item its own prefetch loaded, and each card's
  prefetch loads its title
- **THEN** the first frame shows every card's title

#### Scenario: A page that never settles

- **WHEN** each prefetch of a page builds a new component that prefetches
- **THEN** `PumpPageAsync` throws, saying the page still asks for data after ten rounds

#### Scenario: A component that keeps a node built from its data

- **WHEN** a page, or a component a page composes, loads a title and keeps the text it builds from it, and the test calls
  `PumpPageAsync`
- **THEN** the first frame reads the title, and the component was built once

#### Scenario: A page handed again

- **WHEN** a page that loaded its data is pumped again as a fresh instance handed the same arguments
- **THEN** it is drawn with what the first one loaded
