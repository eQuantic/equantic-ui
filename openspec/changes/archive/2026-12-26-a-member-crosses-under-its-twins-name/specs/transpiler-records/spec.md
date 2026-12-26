## MODIFIED Requirements

### Requirement: A twin writes the JSON the server's serializer writes

A twin that holds a field, private state or a parameter of a primary constructor SHALL write in JSON only what `System.Text.Json` writes under `EqJson.Options`: public instance properties with a public getter, what `[JsonInclude]` adds and `[JsonIgnore]` takes out, each under its twin's name, which is the wire's, and read through its member.

#### Scenario: A public field

- **WHEN** a server action receives a class with `public int Total = 7;`
- **THEN** its JSON is `{}`, as the server writes it
