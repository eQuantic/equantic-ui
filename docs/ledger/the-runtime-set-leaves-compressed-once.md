- **2026-12-25 · The runtime's set is compressed once, when it is built**: a Task under #2297's measurement
  ([#2338](https://github.com/eQuantic/equantic-ui/issues/2338)). The Server compressed every module of the set again for
  every request, at the quality an answer is compressed at while it is written, and a published app's modules had better
  copies beside them that nothing sent. The build that writes the set now compresses each module in Brotli and in gzip at
  their best level, the Server embeds the copies, and the SDK's route for an app's modules answers with the ones a publish
  left. On the benchmark app published to Kestrel, the 23 modules `/` loads go from 212,569 to 180,830 bytes of Brotli,
  and from 292,793 to 210,259 of gzip, with no line of the runtime changed. A copy is sent only once it has been read to
  decompress to its module, never by its date: a publish once held the modules of the build before it under the new names
  (#361) (`openspec/specs/served-assets`, `openspec/specs/served-runtime`).
