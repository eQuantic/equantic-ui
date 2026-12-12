## ADDED Requirements

### Requirement: A vector's gradient is declared in the container the document holds

The web SHALL declare each vector gradient once in the document's `#eq-vectors` container, and SHALL believe declared only
what that container holds. When the container it used goes away and the document holds another, the registry SHALL
read that one's ids alone, so a gradient only the old one held is declared again.

#### Scenario: A container replaced by one that already has its defs

- **WHEN** a gradient was declared, and the container is replaced by another whose `<defs>` does not hold it
- **THEN** the next shape that names it declares it in the new container
