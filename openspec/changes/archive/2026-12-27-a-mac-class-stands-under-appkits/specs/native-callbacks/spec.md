## ADDED Requirements

### Requirement: A class of the macOS shell stands under AppKit's, whoever asks first

The macOS shell SHALL load AppKit before it takes the parent of a class it registers, SHALL throw, naming the class, where
AppKit has no such parent, and SHALL hand the class to every thread that asks only once it is registered with its methods.

#### Scenario: Nothing has loaded AppKit yet

- **WHEN** eight threads of a process that has loaded no framework ask at the same moment for the view's class and for the
  accessibility element's
- **THEN** each is handed a class whose instances answer the shell's own methods and those of the AppKit class it stands
  under, and the process ends

#### Scenario: A parent AppKit does not have

- **WHEN** a class is asked for under a name AppKit has no class for
- **THEN** an `InvalidOperationException` names both, and no class is registered
