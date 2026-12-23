## 1. The browser

- [x] 1.1 A spec of what a frame owes the page, every case failing on `main`'s code
- [x] 1.2 The builder's position keeps a record, with the names its lowering leaves open
- [x] 1.3 What stands around the subtree is done again to what a frame drew (`DrawnSubtree`)
- [x] 1.4 A frame that cannot stand alone has the page lower what is above it, and build nothing
- [x] 1.5 What follows a write is one list, asked for by a pass and by a frame
- [x] 1.6 The components a frame drew mount and leave, and its shortcuts replace the ones it had
- [x] 1.7 `onEnd` is told in the frame after the one that drew the resting value, whoever drew it
- [x] 1.8 A component lowered alone that leaves other names open is lowered with the page

## 2. The engine

- [x] 2.1 `BuildOwner.EndFrame` ends the frame it is called in, and the twin is generated from it

## 3. Proof and documentation

- [ ] 3.1 Each part of the change taken out fails its own case
- [ ] 3.2 The runtime's suite, the web and the native suites
- [ ] 3.3 A ledger entry citing #2751, and the served runtime's delta
- [ ] 3.4 Archive the change
