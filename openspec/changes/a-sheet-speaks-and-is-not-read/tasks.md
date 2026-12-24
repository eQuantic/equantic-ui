## 1. A move is said once and leaves nothing (#1444)

- [x] 1.1 `speak` holds the words for half a second, and the sheet's lowering and the carry's announcer say through it
- [x] 1.2 The server draws the status empty and the field before the grid, as the browser does
- [x] 1.3 A sheet that arrives on Photon says nothing until it moves
- [x] 1.4 `AnnouncedTree` leaves the empty region out, and the four entries that waited on #1444 leave the parity baseline
- [ ] 1.5 NVDA with Chrome and Firefox, and VoiceOver with Safari and Chrome, on the sample's sheet built with the change

## 2. Proof and documentation

- [ ] 2.1 The new tests fail with the change taken out, on each side
- [x] 2.2 A ledger entry under `docs/ledger/`. The wiki says nothing of how a move is announced, and neither does the
  company site
