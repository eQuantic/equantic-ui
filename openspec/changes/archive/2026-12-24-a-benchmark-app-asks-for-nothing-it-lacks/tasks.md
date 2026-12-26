# Tasks

- [x] 1.1 The WebAssembly app links only what it has. Verify: `./benchmarks/run.sh --quick` passes its parity check, and fails naming the stylesheet with the link back
- [x] 1.2 The parity check fails on a request refused: an answer that is an error, a connection dropped, a socket that never opens. Verify: `AStepIsReadAfterItsAnswerTests.ARequestThatIsRefused_FailsTheRun_ThoughTheFrameworksBehaveAlike`
- [x] 1.3 One request refused in two steps is told once. Verify: `AStepIsReadAfterItsAnswerTests.WhatTheBrowserSaid_IsInTheResult_UnderTheStepItWasSaidIn`
- [x] 1.4 The benchmark's README says so, and the ledger has its entry
