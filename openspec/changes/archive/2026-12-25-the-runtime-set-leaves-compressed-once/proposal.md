# Proposal

Closes #2338.

## Why

- **Every first visit downloads more of the runtime than it has to.** The Server compresses the runtime's set again for
  every request, at the quality an answer is compressed at while it is written, Brotli's 4. The core left in 194 KB, and
  at Brotli's best quality it takes 165 KB: 15% of what a first load waits for, with no line of the runtime changed.
- **Every request pays for it.** The set never changes under one address, and each request compressed the same 600 KB.
- **An app's modules had better copies beside them.** A publish writes a `.br` and a `.gz` of each at the best level, and
  only `MapStaticAssets` answers with them. The modules are answered by the SDK's own route, which did not.

## What Changes

- `eqc runtime-set` compresses each module of the set, in Brotli at quality 11 and in gzip at level 9, and the Server
  embeds the copies beside the set and answers with them.
- The SDK's route for an app's modules answers with the copy a publish left beside the module, once it has read that the
  copy is that module's.
- One rule chooses the encoding from `Accept-Encoding`, for the set, the modules and the faces a theme ships.

An app writes nothing, and nothing of its own changes.

## Impact

- `eQuantic.UI.Compiler` (`CompressedRuntimeSet`), the Server's `BundleRuntime`, `ServedRuntimeSet`, the two routes.
- The Server's assembly grows by the copies, about 1.1 MB. The package's files for tools (`tools/runtime/`) do not change.
- `openspec/specs/served-assets`, `openspec/specs/served-runtime`.
