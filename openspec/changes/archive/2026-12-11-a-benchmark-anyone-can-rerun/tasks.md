# Tasks

## 1. The apps

- [x] 1.1 `shared-data`: the seeded generator, the records, the validation and the receipt, with tests that the data is the
      same on every call and that the gestures the harness measures can change something in it
- [x] 1.2 `equantic-ui`: BenchBoard in factories and typed styles, `[ServerAction]` for the submit, built from this tree
- [x] 1.3 `blazor-server` and `blazor-webassembly`: the template of the pinned SDK, prerendering on, the same three routes
- [x] 1.4 Check against the real thing: the three apps built, published and served behind the proxy, and the parity
      check passing over the same gestures in a browser

## 2. The proxy and the harness

- [x] 2.1 `infra`: one YARP proxy over TLS and HTTP/2, its own compression off; the run fails when a response is not `h2`
- [x] 2.2 `harness`: the parity check, the bytes with their encodings, the first working click, FCP and LCP, the click
      latencies, the heap, the server's memory per session and the offline check; the shuffled order; raw JSON per round
- [x] 2.3 `ENVIRONMENT.md` per run, and the labelling of a run that is not on a GitHub-hosted runner
- [x] 2.4 The report writer: `REPORT.md` and the README's section from a run's raw JSON, the placeholder when there is none,
      and a test that a sample result leaves none behind and that the committed files are the writer's output
- [x] 2.5 Check against the real thing: a `--quick` smoke run end to end, every metric collected and the report filled

## 3. The rest

- [x] 3.1 `run.sh`, `benchmarks.sln`, `.github/workflows/benchmarks.yml`, `.gitignore`
- [x] 3.2 `scripts/ci-changes.sh` treats `benchmarks/` as a document, with its self-test, and the `working-agreement` spec says so
- [x] 3.3 The repository's guards read the benchmark without choking: `eQuantic.UI.Web.Tests` passes, and the decision on
      each guard that could scan `benchmarks/` is in the pull request
- [x] 3.4 Documentation: `benchmarks/README.md` (the ids, the placeholders, how to rerun), `benchmarks/apps/CONTRACT.md`,
      one ledger entry under `docs/ledger/`
- [x] 3.5 Archive this change (`openspec archive a-benchmark-anyone-can-rerun --yes`) in this pull request, before it
      merges, and verify that `openspec/specs/benchmarks` reads its requirements
- [x] 3.6 CI runs the harness's tests whenever `benchmarks/` or the README changes (`benchmark-harness`, the classifier's
      `benchmarks` switch with its self-test), not as a required check: the review found the report's guard ran nowhere
