# Tasks

## 1. The vocabulary

- [x] 1.1 `Canvas.OnPointerCancel`, the factory's `onPointerCancel` and the twin's member and wire type. Verify: the public surface declares the member and the factory's new signature, and the transpiled factory passes it

## 2. Both targets

- [x] 2.1 Photon's host calls it in `EndArmedPress`, once, and hears no up after it. Verify: a shell's cancel and a second press each give the canvas one cancel and no up, and fail without the call
- [x] 2.2 The web's lowering listens for `pointercancel`. Verify: the lowered canvas calls the handler once, and declares no cancel it does not hear
- [x] 2.3 A canvas that hears only the cancel takes the press, on both targets. Verify: Photon registers its region, and the web marks it interactive

## 3. Proof

- [x] 3.1 The wiki's canvas page in all five languages, on the branch named like this one
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2491
- [x] 3.3 The full local suites
