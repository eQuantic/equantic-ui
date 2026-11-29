# Tasks

## 1. The queue

- [x] 1.1 A ticket per waiter beside the lock, named by arrival and locked while it waits
- [x] 1.2 Only the oldest live ticket tries the lock; a dead one is skipped and removed
- [x] 1.3 The holder inherits the lock as before; the ticket goes when the lock is taken or the wait is given up

## 2. Proof

- [x] 2.1 Five waiters arriving 0.8s apart run in arrival order; fails four of four against the old loop
- [x] 2.2 A waiter killed while it waits, and a ticket left by hand, block nobody; fails when every ticket counts as live
- [x] 2.3 The self-test's earlier cases still pass

## 3. Documentation

- [x] 3.1 The pipeline skill's sentence on the lock, and one entry under `docs/ledger/`
