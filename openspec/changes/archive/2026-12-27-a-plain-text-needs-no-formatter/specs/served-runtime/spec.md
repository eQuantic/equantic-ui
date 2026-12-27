# served-runtime

## ADDED Requirements

### Requirement: A value's own text brings no formatter

The module of the runtime's set that writes a value C# gives no format SHALL import, directly or through another module, neither the
number pictures, nor the currencies, nor the exact digits of a double. What rounds a number SHALL be a module without the rest of .NET's mathematics.

#### Scenario: The plain text's imports

- **WHEN** the set's metafile is read
- **THEN** no static path goes from the module of the plain text to the formatter, and the build's test names the modules on one that does
