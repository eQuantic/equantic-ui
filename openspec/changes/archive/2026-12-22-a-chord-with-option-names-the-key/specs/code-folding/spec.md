## MODIFIED Requirements

### Requirement: The keys of folding

The defaults SHALL bind `Fold` and `Unfold` to ⌥⌘[ and ⌥⌘] on Apple and Ctrl+Shift+[ and Ctrl+Shift+] elsewhere,
`FoldRecursively` and `UnfoldRecursively` to ⌘K ⌘[ and ⌘K ⌘], `ToggleFold` to ⌘K ⌘L, `FoldAll` to ⌘K ⌘0 and
`UnfoldAll` to ⌘K ⌘J, Ctrl standing for ⌘ elsewhere. With no region to act on they SHALL claim nothing.

#### Scenario: No region at the caret

- **WHEN** the caret stands on line 0 of the document above and ⌥⌘[ is pressed
- **THEN** the key is not claimed

#### Scenario: The bracket's key with Option

- **WHEN** ⌥⌘[ is pressed on a US keyboard, where the key types `“`, and on a German one, where it is ⌥⌘5
- **THEN** the region at the caret folds on both
