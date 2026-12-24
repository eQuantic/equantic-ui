## ADDED Requirements

### Requirement: A focus takes the size its child was drawn at

On the web, the host of a `Focus` and of a `FocusScope` SHALL take `100%` of each axis that what its child lowered to takes `100%` of, with the child's `max-width` and a minimum of 0 on that axis, also when the child is a component, as a `SafeArea` does. On an axis its child does not fill it SHALL state no size.

#### Scenario: A number field in a row

- **WHEN** a `Row` that fills its width holds a `NumberInput`, which draws its field inside a `Focus` that settles what was typed when the keyboard leaves
- **THEN** the field is as wide as the row on the web, as on Photon and as it was before it had a `Focus` around it

#### Scenario: A component that states its own width

- **WHEN** a `Row` that fills a window 720 tall holds a `Focus` around a component that builds a box 80 wide filling its height
- **THEN** the focus's host is 80 wide and 720 tall
