## ADDED Requirements

### Requirement: An item put in order lands on what a press there would reach

The list an item carried by a pointer is offered to SHALL be found as a drop zone's is (`drop-zones`, "A carried item lands
on what a press there would reach"): what stands over a list and draws or answers at the pointer SHALL keep the item from
it, and what the list itself holds SHALL NOT.

#### Scenario: A bar over a column

- **WHEN** a painted bar that is no part of column `done` is drawn over it, and card `a` is released with the pointer over
  the bar
- **THEN** no `OnDropped` runs, and `done`'s `OnHovered` received no place there

#### Scenario: A card over a card

- **WHEN** card `a` is released with the pointer over another card of column `done`
- **THEN** `done`'s `OnDropped` receives the drop
