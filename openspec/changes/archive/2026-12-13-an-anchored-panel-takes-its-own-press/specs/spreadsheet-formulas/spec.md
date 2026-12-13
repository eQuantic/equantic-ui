## ADDED Requirements

### Requirement: The formula bar's hint survives only a press that points

When the formula bar holds the entry and shows the hint of a call, a press on the grid that points a reference into
that call SHALL keep the hint, on the web and on Photon, though the press takes the keyboard from the bar's field. The
bar's field losing the keyboard to anything else, a page's control, the name box, another window, SHALL close the hint,
as the cell's editor closes its own, and a later press that points SHALL NOT bring it back: the hint survives only the
press that took the keyboard from the bar.

#### Scenario: A press that points from the bar

- **WHEN** the formula bar holds `=SUM(` with its hint showing, and B2 is pressed
- **THEN** the bar reads `=SUM(B2` and the hint still shows, marking the first argument

#### Scenario: The bar's field loses the keyboard

- **WHEN** the formula bar holds `=SUM(` with its hint showing, and a page's button is pressed
- **THEN** the hint closes

#### Scenario: A press that points after the keyboard went elsewhere

- **WHEN** the formula bar holds `=SUM(` with its hint closed by the keyboard leaving the bar for a page's field, and B2
  is pressed
- **THEN** the bar reads `=SUM(B2` and the hint stays closed, as the cell's does
