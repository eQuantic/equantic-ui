# web-lowering Specification

## Purpose
How the browser's half of the web realizer reaches a lowering for every node kind the vocabulary declares: a
strategy per kind in one table that `tsc` checks for completeness, and, for a kind only some pages show, a declared
owner module that registers the lowering when the node's class loads, failing loudly when it has not.

## Requirements

### Requirement: Every node kind the vocabulary declares has its lowering in the browser

The browser's half of the web realizer SHALL reach a lowering for every node kind the vocabulary
declares: either the core lowers it, or the kind is declared deferred to one owner module, which
registers its lowering when it loads. A kind with neither SHALL fail the runtime's build or its test
suite, naming the kind, never reach a page.

#### Scenario: A kind the vocabulary gains

- **WHEN** the vocabulary declares a node kind and the generated kinds are regenerated, with no
  lowering and no owner given for it
- **THEN** the runtime's type check fails, naming the kind

#### Scenario: Every generated kind is reached

- **WHEN** the suite walks every kind the generated list of node kinds holds
- **THEN** each one has a core lowering, or an owner module that, once imported alone, has registered
  a lowering for that kind

#### Scenario: An owner that registers nothing

- **WHEN** a deferred kind's owner module stops registering its lowering
- **THEN** the suite fails, naming the kind and the owner module

### Requirement: A deferred kind's lowering is loaded only with the code that builds its node

The lowering of a deferred node kind SHALL be imported by the module of that node's class and by no
module of the core lowering, so that a page whose code never builds such a node never loads its
lowering, and a page that builds one has it registered before the node is built. A page served with
such a node SHALL hydrate onto the server's markup exactly as it did when every lowering was in one
module.

#### Scenario: The core does not import a deferred lowering

- **WHEN** the import graph of the core lowering is read
- **THEN** it holds no module of a deferred kind's lowering, and each of those is imported by its
  owner module alone

#### Scenario: A served page that shows a deferred node

- **WHEN** a page holding a code surface, a sheet surface and a table viewport is rendered by the
  server and hydrated in the browser
- **THEN** the browser lowers each to the same DOM the server wrote, attribute for attribute and class
  for class, and the page adopts the served markup without drawing over it

### Requirement: A node kind lowered before its lowering has loaded fails loudly

When the browser is asked to lower a node of a deferred kind whose owner module has not been loaded,
it SHALL throw an error naming the node kind and the module that registers its lowering. It SHALL
never write an empty element, a placeholder, or nothing in its place. A node with a kind the
vocabulary does not declare SHALL still throw, naming the kind.

#### Scenario: A deferred node with no owner loaded

- **WHEN** a code surface node is lowered in a runtime that has loaded the core lowering and not the
  code surface's owner module
- **THEN** the lowering throws an error whose message names `codeSurface` and the owner module

#### Scenario: A kind this bundle has never heard of

- **WHEN** a node whose kind is not one the vocabulary declares is lowered
- **THEN** the lowering throws, naming the kind, as it did before this change
