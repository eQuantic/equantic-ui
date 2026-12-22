## 1. The stream's clock

- [ ] 1.1 The lifetime and the heartbeat go by the app's `TimeProvider`. Verify: `AStreamPastItsLifetime_Ends_SoItsTopicsAreBoundAndAuthorizedAgain` and `AnIdleConnection_SendsAHeartbeat` fail with either left on the machine's clock, with a stream that outlives its lifetime, and with a subscription accepted on a stream that ended

## 2. The tests that a busy machine decided

- [ ] 2.1 The test of the lifetime, and the test of the stopping app, which counted heartbeats, pass on a machine kept busy between their steps, where the ones they replace fail
- [ ] 2.2 The three tests that a heartbeat proved wait for an event published after. Verify: they fail when a topic reaches a page that is not bound to it
- [ ] 2.3 The runtime's test of a drag held past a table's cells moves its own clock. Verify: the one it replaces fails with the event loop busy, and the new one fails when a frame asks for no other and when a drag let go still scrolls

## 3. Documentation

- [ ] 3.1 One entry for the ledger citing #2668, as a file of its own under `docs/ledger/`, and what was found in the other tests on the issue
