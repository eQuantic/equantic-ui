# Tasks

## 1. The fix

- [x] 1.1 `EndArmedPress` leaves out the gesture that took the press, and the scrollers around a table go on with its pan
- [x] 1.2 `TakePress`: the table's pan, the scroll's pan, a drag, an item picked up and a menu's hold take the press by it
- [x] 1.3 A release ends what it left armed

## 2. The proof

- [x] 2.1 `AGestureThatTakesAPressEndsTheOthersTests`, which fails over the code before the fix
- [x] 2.2 The wrong fixes: each gesture's old list put back, a table's pan that lets go of the scrollers around it, a drag
  that ends itself, and a release that leaves what is armed

## 3. The words

- [x] 3.1 The ledger entry
