## 1. Escape

- [x] 1.1 `lowerAnchored` declares Escape only while the panel is open
- [x] 1.2 Tests: a closed motion panel holds no Escape, and an open panel before it closes on Escape. Both fail without the fix, and the second fails with the wrong fix of declaring it only without motion

## 2. The door

- [x] 2.1 `readAfterRender` keeps a generation per model and door, and a stale frame or timeout writes nothing
- [x] 2.2 Test: two renders within 48 ms leave the door at the second's text and caret at every step. It fails without the fix (36 ms stale) and with a timeout-only fix (16 ms stale)
