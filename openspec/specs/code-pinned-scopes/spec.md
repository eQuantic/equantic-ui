# code-pinned-scopes Specification

## Purpose
Where a person is in a long file, on both targets: which lines that open the scopes at the top of the view stay
pinned over the code, when a language service is asked for them and how they follow the text until it answers, how
one gives way to the next, and what the editor brings into view under them.

## Requirements

### Requirement: The scopes around the top of the view are pinned over it

`CodeEditor` SHALL keep over its code, at the top of the view, the line each scope the view starts inside begins on, from
the outermost in. A scope SHALL be a symbol its `SymbolProviders` answer, at any depth, from the line its name is on to the
end of its range, an end at a line's first column being the line before's. A scope's line SHALL be pinned from when it
would go above its place, one line down for each scope pinned around it, until the scope's last line comes to that place,
and from there that line SHALL push it up. A scope with no visible line between its first and its last, a folded one
included, SHALL NOT be pinned, and of two that start on one line only the longer SHALL be. No more lines SHALL be pinned
than `CodePinnedScopes.Most`, five to begin with, nor than a quarter of the view's lines, rounded, and with more scopes
than that the outer ones SHALL be. With `PinScopes` false, with no provider, and in an editor that grows with its code,
nothing SHALL be pinned.

#### Scenario: Inside a method

- **WHEN** a class holds a method of forty lines and the view starts at the method's tenth
- **THEN** the class's line is at the top of the view and the method's right under it, over the code

#### Scenario: The end of a scope

- **WHEN** the view scrolls until the method's `}` is where the method's pinned line is
- **THEN** that line goes up with the `}`, behind the class's, and the next method's takes its place when it reaches it

#### Scenario: More scopes than room

- **WHEN** a view of twelve lines starts inside four scopes, one in the other
- **THEN** the three outer ones are pinned

#### Scenario: A folded method

- **WHEN** the method the view starts at is folded
- **THEN** the class's line is pinned and the method's is not

### Requirement: The pinned lines follow the text

The providers SHALL be asked when a document opens, when they change, and once nobody has typed for
`CodePinnedScopes.Delay`, 300 ms to begin with. Between two answers the scopes SHALL move with every edit,
and one whose name was inside what an edit replaced SHALL be dropped. An answer about a text that has changed since SHALL be dropped. When a provider throws, `CodeSymbols.Failed` SHALL say so, and with no
answer from any other the scopes SHALL stay as they were. A scroll SHALL ask nothing.

#### Scenario: Typing over a pinned method

- **WHEN** two lines are typed above a method whose line is pinned
- **THEN** the same method's line stays pinned, before any provider answers again

#### Scenario: A stretch written anew

- **WHEN** one edit replaces a stretch that holds the names of several methods
- **THEN** none of them is pinned until a provider answers again, and the class around the stretch still is

#### Scenario: A late answer

- **WHEN** a provider answers after another edit
- **THEN** its answer changes nothing

### Requirement: A pinned line is the code's line

A pinned line SHALL be drawn over the code's own surface with its number, its mark in the gutter, a problem's included, and its
colours, and slide sideways as far as the code does. A hairline SHALL be under the last. The wheel over one SHALL scroll the code. It SHALL NOT
be a stop of the Tab key, nor be read by a screen reader, which reads the line in its place. A press on one SHALL put the
caret before the scope's name, record the jump, bring that line to where it was pinned and leave the keyboard with the
code. The pointer over one SHALL NOT be over the code behind it.

#### Scenario: A press

- **WHEN** a person presses the pinned line of a method
- **THEN** the caret is before the method's name, its line stands under the class's, what is typed goes into the code, and
  Go back returns to where the caret was

### Requirement: Nothing brought into view is behind the pinned lines

When the editor or the caret's own movement brings a line into view, the line SHALL stand under every line pinned over it
there, and a line behind a pinned one SHALL count as out of view. The light bulb SHALL take the
view under the pinned lines as the view it stands in. The completion list, the notes and the cards stand in the window, over
the code and what is pinned on it, and one that belongs to a line behind the pinned ones SHALL leave with the line and come
back with it.

`CodeSurface.ScrollPadding` SHALL be the room the surface keeps around its caret when it brings it into view, on the web and
on Photon, and none to begin with. On Photon it SHALL be no more than the view has beside the caret, the room over it first,
so a view shorter than the room still shows the caret.

#### Scenario: The caret going up

- **WHEN** the caret goes up one line at a time from the end of a method to the file's first line
- **THEN** the caret's line shows whole under the pinned lines at every step

#### Scenario: A view shorter than the room

- **WHEN** a surface asks for more room than its view is tall, and the caret moves on Photon
- **THEN** the caret's line shows whole

#### Scenario: A list of a line behind the pinned ones

- **WHEN** the completion list is open and the code scrolls until the caret's line is behind the pinned lines
- **THEN** the list is not shown, and it shows again once the line is under them
