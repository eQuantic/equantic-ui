## 1. The first step is heard (#2841)

- [x] 1.1 The region is made as an item takes the focus, for a sortable list and for a zone
- [x] 1.2 The region of an item in a modal dialog is in that dialog
- [x] 1.3 An item focused before the page is alive has its region and its description
- [x] 1.4 The reconciler's children stay before what someone else put after them
- [x] 1.5 NVDA with Chrome and with Firefox on the sample's board, in the page and in a modal dialog: the first step is
  heard, and it was not before

## 2. Proof and documentation

- [x] 2.1 The new tests fail without the change and with each plausible wrong one: a region always at the page's root, one
  made as it speaks, an item focused before the listener, a child placed after what follows
- [x] 2.2 The served runtime's core measured against the change it stands on: 36 bytes less, recorded
- [x] 2.3 A ledger entry under `docs/ledger/`. The wiki does not say how a carry's steps are announced, and neither does
  the company site
