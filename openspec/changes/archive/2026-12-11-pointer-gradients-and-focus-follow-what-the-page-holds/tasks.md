## 1. The code surface

- [x] 1.1 What pressed the surface is kept on its position's state, written by every `pointerdown`
- [x] 1.2 The note and the list stop `pointerup`, and the surface's `pointerup` returns over a pressable after releasing its capture
- [x] 1.3 Tests: a finger presses once across a render, a mouse after a finger is read from `mousedown`, and no release over a note, the list or a pressable reaches the model, while a drag from the code to the list still does

## 2. The gradients

- [x] 2.1 Adopting a container leaves the registry holding exactly its ids
- [x] 2.2 Tests: a gradient is declared again in a container adopted after the old one went away, and in a `<defs>` replaced inside the same container

## 3. The entry

- [x] 3.1 An entry that selects on focus forgets a press when the focus leaves, and tells the page only when it asked
- [x] 3.2 Tests: a press, a blur, then a keyboard focus selects all, and a blur reaches no page that did not ask
