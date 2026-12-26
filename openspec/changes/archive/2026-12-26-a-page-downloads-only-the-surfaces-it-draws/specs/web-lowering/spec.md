## ADDED Requirements

### Requirement: A deferred kind's after-write work arrives with its lowering

The module of a deferred node kind SHALL register what the kind owes the document after a write when it loads, and whoever
writes a tree or takes one away SHALL ask the surfaces the page loaded, in one stated order whatever order they loaded in. A
second surface under a name SHALL throw, naming it.

#### Scenario: Each owner brings its surface

- **WHEN** the owner module of a table, a canvas, a layout builder, a custom layout, a web frame or a camera preview is loaded alone
- **THEN** that surface is registered, and loading what the core loads registers none

#### Scenario: A render, a frame and an unmount

- **WHEN** a page renders, an animated builder writes its own frame, or a root is unmounted
- **THEN** every surface the page loaded is settled after each write, and lets go of what the unmount took away
