- **2026-12-09 · CI installs the mobile workloads from one pinned set**: a Bug under #2069
  ([#2151](https://github.com/eQuantic/equantic-ui/issues/2151)). The macOS jobs installed the iOS and Android workloads
  with no version, so the newest set of the SDK's band arrived under an unchanged tree: 10.0.405.1 replaced 10.0.404
  (`microsoft.net.sdk.ios` 27.2.10029 for 27.2.10000) and every macOS samples build failed the iOS simulator head's code
  signing, which stopped the merge queue. The three installs now take `--version` from `EQ_WORKLOAD_SET`, written once at
  the top of `ci.yml`. global.json's `workloadVersion` was measured and left out: it fails every build on a machine
  without exactly that set installed (MSB4242). The newer set's failure is kept as
  [#2152](https://github.com/eQuantic/equantic-ui/issues/2152). Proposed and archived through OpenSpec, with no
  requirement of the product moving.
