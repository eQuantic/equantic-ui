## ADDED Requirements

### Requirement: Android sets a variable face on its weight axis

On Android, text in a shipped family whose chosen file covers a range of weights SHALL be set with the
file's `wght` axis at the weight asked, clamped to that range, as Apple, Windows and the web set it. The typeface
SHALL be asked for at the weight it reads in the file, and below Android 9 without the bold style, so no fake bold
is laid over the instance the axis sets.

#### Scenario: Six weights along the axis

- **WHEN** "Handgloves" is measured by the Android shell at 170 dp in a variable test face whose glyphs are 0.5 of an
  em wide at 100, 1 at 400 and 1.5 at 900, at Thin, Light, Regular, Medium, Bold and Black
- **THEN** it measures 10 × 170 × 0.5, 0.83, 1, 1.1, 1.3 and 1.5 dp, to the whole dp each glyph's advance is rounded to
