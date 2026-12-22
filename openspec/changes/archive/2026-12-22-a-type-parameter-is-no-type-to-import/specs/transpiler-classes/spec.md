# transpiler-classes

## ADDED Requirements

### Requirement: A generic method declares its type parameters in TypeScript alone

A generic method SHALL declare its type parameters in TypeScript and none in plain JavaScript, where they are a syntax
error that keeps the module from loading, whatever type declares it: a component, a class, a record, a struct or a
static class.

#### Scenario: A component's generic method in plain JavaScript

- **WHEN** a component declares `static T Same<T>(T value)` and its file is compiled in plain JavaScript
- **THEN** the method is written `static same(value)`, the module loads, and a call answers what .NET answers

#### Scenario: The same method in TypeScript

- **WHEN** the same file is compiled in TypeScript
- **THEN** the method is written `static same<T>(value: T)`
