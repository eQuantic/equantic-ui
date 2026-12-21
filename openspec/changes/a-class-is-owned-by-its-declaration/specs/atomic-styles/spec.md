## ADDED Requirements

### Requirement: A shared class draws only the declaration it was named for

The web SHALL draw every element with the rule of its own declaration. The server's `StyleSink` and the runtime's
registry SHALL each keep, for every atomic class they name, the key it was named for (the declaration, after its
state family), and SHALL compare a key with that owner, character for character, before handing out a name. A name
owned by another key SHALL never be handed out: the key SHALL take the first name of its probe sequence (probe 0 is
the hash of the key, probe n the hash of the key, `\u0004` and n, each through the `eq-_` escape) that is free or its
own. This SHALL hold for the resting family, every state family and the scrolled family.

#### Scenario: Two avatars that share a hash, on the server

- **WHEN** one render writes `background-image:url("https://cdn.example.com/avatars/112789.png")` on one element and
  `background-image:url("https://cdn.example.com/avatars/349192.png")` on another, both of which hash to `1atoroj`
- **THEN** the first element carries `eq-1atoroj`, the second carries another name, and the served sheet holds one
  rule for each URL, each under the name its element carries

#### Scenario: An avatar written to take the class of display:none

- **WHEN** a render writes `display:none` on one element and then
  `background-image:url("https://cdn.example.com/u/77774366.png")` (which also hashes to `uydnfn`) on another, and
  again in the opposite order
- **THEN** in both orders the hidden element's rule is `display:none`, the avatar's rule is its `background-image`,
  `StyleSink.HidesAt` reports only the hidden element hidden, and the two carry different names

#### Scenario: The same two avatars, in the browser

- **WHEN** the runtime atomizes the two avatars of the first scenario, with no served sheet
- **THEN** the CSSOM holds one rule for each URL under the name its element carries, and `atomicDeclaration` reads
  each element's own URL

### Requirement: The browser takes the names the server gave

The runtime SHALL read the served `eq-atomic` sheet, once and before it names its first class, as the set of its
rules, and SHALL treat a served name as owned by a key exactly when the rule text that key would be written with,
under that name, as the server's style element writes it, is one of them. A served name SHALL never be given to
another key. A key the server named SHALL therefore get the server's name in the browser, whatever order either side
met the keys in.

#### Scenario: A collision the server resolved, lowered in the other order

- **WHEN** the server renders `display:none` before the avatar that hashes alike, and the browser hydrates the page
  lowering the avatar first
- **THEN** the browser gives each element the name the served markup carries, inserts no rule, and the page hydrates
  without repainting either element

#### Scenario: A name the server never minted

- **WHEN** after hydration the browser lowers a key no served rule names, whose probe 0 is a served name owned by
  another key
- **THEN** the key takes the next free probe, and the served rule is left as served

### Requirement: The two producers write the same names and the same rule texts

The server's lowering and the runtime's twin SHALL give every key the same name and write its rule with the same text,
for every family, and the cross-pin fixture SHALL hold both, written by C# and replayed by the twin.

#### Scenario: The fixture replayed

- **WHEN** the twin replays the fixture's keys, including a pair that collides and each family's rule text
- **THEN** it writes the same names, probes included, and the same rule texts as C#

#### Scenario: A page that collides nowhere

- **WHEN** a sample page in which no two keys share a hash is served before and after this change
- **THEN** its markup and its `eq-atomic` sheet are the same bytes

### Requirement: A gradient's id names one run

The web SHALL paint every vector path with the gradient run it declares. The registry that holds a document's
gradient definitions (the server's render sink, the runtime's document container, or one drawing's own run map where
there is no sink) SHALL own the ids by the run's key, as the atomic registries own classes, and the runtime SHALL
adopt the served definitions' owners.

#### Scenario: Two runs that share a hash

- **WHEN** one page paints two shapes with two different gradient runs whose keys hash alike
- **THEN** the document declares two definitions under two ids, and each shape's `url(#…)` names its own run's

### Requirement: A shared name is minted only through its registry

A test SHALL read the sources of the web realizer and of the runtime and SHALL fail on a call to the hash that names a
shared thing (`StyleAtomizer.Hash`, `StyleAtomizer.AtomicClass`, `hashDeclaration`, `atomicClass`) outside the owning
registries, against a baseline that may only shrink and names each remaining use with its reason.

#### Scenario: A new name hashed outside the registry

- **WHEN** a lowering writes a class as `eq-` and `hashDeclaration` of its declaration
- **THEN** the guard fails, naming the file and the line
