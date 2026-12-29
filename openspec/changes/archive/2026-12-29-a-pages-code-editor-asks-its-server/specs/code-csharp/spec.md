## ADDED Requirements

### Requirement: A project is forked for each who edits

`CSharpProject.Fork()` SHALL answer a project with the settings, the references and the files of the one it is asked of, as they
stand at that moment. What is typed, added or removed in either afterwards SHALL NOT be in the other. The references SHALL be shared
and never read again.

#### Scenario: Two people in one file
- **WHEN** a project with `Shapes.cs` is forked twice, `class Circle` is typed in `Program.cs` of the first, and `Program.cs` of the
  second is asked for the names at a word that starts with `C`
- **THEN** `Circle` is not among them, and a type of `Shapes.cs` is

#### Scenario: What a fork costs
- **WHEN** ten forks of a project each answer one question
- **THEN** the references of the project were read once
