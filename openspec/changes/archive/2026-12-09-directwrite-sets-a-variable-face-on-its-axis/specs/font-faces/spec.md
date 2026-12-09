## ADDED Requirements

### Requirement: Windows sets a variable face on its weight axis

On Windows, text in a shipped family whose chosen file covers a range of weights SHALL be set with the file's `wght`
axis at the weight asked, clamped to that range, as the Apple shell and the web set it.

#### Scenario: Six weights along the axis

- **WHEN** "Handgloves" is measured by DirectWrite at 17 dp in a variable test face whose glyphs are 0.5 of an em wide
  at 100, 1 at 400 and 1.5 at 900, at Thin, Light, Regular, Medium, Bold and Black
- **THEN** it measures 10 × 17 × 0.5, 0.83, 1, 1.1, 1.3 and 1.5 dp, the widths CoreText measures
