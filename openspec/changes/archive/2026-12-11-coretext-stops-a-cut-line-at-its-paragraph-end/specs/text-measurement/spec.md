## ADDED Requirements

### Requirement: On CoreText a cut line stops at its paragraph's end

CoreText SHALL rebuild the last shown line of a cut block to the end of its own paragraph, never past a hard break, so
the paragraph after it is neither measured into the line nor drawn on it. A line that ends its paragraph SHALL NOT be
cut: it is drawn as the layout gave it, with no mark, as on DirectWrite, Android and the web.

#### Scenario: A hard break

- **WHEN** "short\nthe second paragraph" is measured and rasterized by CoreText in a 160 box cut to one line
- **THEN** the one line is not marked as cut, measures as "short" alone, and draws the same pixels as "short" alone

#### Scenario: A line cut inside its paragraph

- **WHEN** a paragraph longer than the box, followed by a hard break and another paragraph, is cut to one line
- **THEN** the line is marked as cut, and measures and draws as the same paragraph cut with nothing after it
