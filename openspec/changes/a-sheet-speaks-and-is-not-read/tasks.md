## 1. A move is said once and leaves nothing (#1444)

- [x] 1.1 `speak` holds the words for half a second, and the sheet's lowering and the carry's announcer say through it
- [x] 1.2 The server draws the status empty and the field before the grid, as the browser does
- [x] 1.3 A sheet that arrives on Photon says nothing until it moves
- [x] 1.4 `AnnouncedTree` leaves the empty region out, and the four entries that waited on #1444 leave the parity baseline
- [x] 1.5 NVDA with Chrome and with Firefox on the sample's sheet built with the change: the same words for every key as
  before it
- [x] 1.6 VoiceOver with Safari and with Chrome, on GitHub's Macs: the same moves as before the change, and an empty status
  after each

## 2. Proof and documentation

- [x] 2.1 The new tests fail with the change taken out, on the server's side, on Photon's and on the page's, and the page's
  with each plausible wrong one: a timer left running, a region never emptied, a sheet that speaks as it appears
- [x] 2.2 A ledger entry under `docs/ledger/`. The wiki says nothing of how a move is announced, and neither does the
  company site
