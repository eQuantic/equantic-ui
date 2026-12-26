# Delta

## MODIFIED Requirements

### Requirement: A token crosses with the fewest legs that say it

Wherever a token is written for another process (a Server Action's argument and result and a theme's
own records, the theme's JSON, and the runtime's generated design system), its More pair SHALL be
written when the token differs from its Standard pair at Medium or at More, and its Medium pair when
that pair is not its More pair. A reader SHALL state each pair it finds, so a token that crosses
SHALL equal the one that was written, and SHALL answer every public member in the browser as it
answers on .NET, wherever the theme states it: as a colour of its own, as a member of any slot or in
a list of one. A token that states no pair above Standard, and a theme none of whose tokens has a
Medium pair of its own, SHALL be written as before this requirement.

#### Scenario: PhotonTheme's JSON

- **WHEN** PhotonTheme is serialized for the browser, and the runtime's design system is generated
- **THEN** both are byte for byte what they were

#### Scenario: Every shape of token, through every writer

- **WHEN** a flat token, one that states only More, one that states only Medium, one that states both, one that steps up at More alone and one whose More pair is back at Standard are each written by the serializer, by the theme's JSON and by the generator, and read back
- **THEN** each comes back equal to what was written, and only the last three carry a Medium pair

#### Scenario: A token read by a page's code

- **WHEN** code that crosses to the browser reads every public member of a token that states a Medium pair and a More pair, built in the browser and arrived with the theme
- **THEN** the browser answers each as .NET does, `Resolve` at `ContrastLevel.Medium` included

#### Scenario: A colour of each shape in every slot

- **WHEN** a token of each of those shapes stands in each member of each slot that holds a colour, or a list of them, and the browser reads the theme's JSON
- **THEN** it reads each member's six legs as .NET answers them

#### Scenario: A field whose border the theme states

- **WHEN** the theme's input slot states a border with a More pair, and the person asks for more contrast once the page has hydrated
- **THEN** every field the browser drew paints its border in the More leg
