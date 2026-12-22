## MODIFIED Requirements

### Requirement: A position's context reads the frame and the tree

A component built through an element SHALL build with a context of its position. It SHALL read the
frame's theme, density, type scale and request for less motion from its owner, and a frame that
hands a different one SHALL build again the components that read a value of the frame and no other.
It SHALL read the app's mode and the route from the same frame, each with readers of its own.
It SHALL answer `InFlow` from whether an `InFlow` is above its position. A context made with no
position SHALL answer `DependOn` and `Find` with null.

#### Scenario: The density changes

- **WHEN** a frame hands a different density
- **THEN** the component that read the density builds again, and a component that read nothing of the
  frame does not

#### Scenario: The request for less motion changes

- **WHEN** a frame hands the other answer for less motion
- **THEN** the component that read `ReducedMotion` builds again and reads the new answer, a stateful
  one hears `OnDependenciesChanged` first, and a component that read nothing of the frame does not
  build

#### Scenario: InFlow

- **WHEN** one component stands under an `InFlow` and another beside it
- **THEN** the first answers true, the second false, and no ambient channel is armed

#### Scenario: The app's mode changes

- **WHEN** a frame hands the other mode
- **THEN** the component that read `AppMode` builds again, a stateful one hears `OnDependenciesChanged` first, and a
  component that read the theme, the density, the type scale, less motion or the route does not build
