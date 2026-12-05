# Tasks

## 1. The vocabulary and the server

- [x] 1.1 Add `FrameMessage`, `FramePost` and `IFrameHost` to Primitives, `OnMessage` and `Post` to `WebFrame` and to its factory, declared in the change's `PublicAPI.Unshipped` files. Verify the build and `NeutralVocabularyTests`.
- [x] 1.2 Add `AllowFrameHostOrigins`, `FrameHostOptions` and its validator, the absent `IFrameHost`, `frameHosts` in the page's configuration and the frame hosts in `frame-ancestors`, with `config EQuantic:FrameHost` in the developer surface. Verify `FrameHostTests`.

## 2. The browser

- [x] 2.1 Write the frame's channel (`frame-channels.ts`), the envelope (`frame-envelope.ts`) and the browser's `IFrameHost` (`devices/frame-host.ts`), registered by name. Verify their specs and `TestRuntime`.
- [x] 2.2 Frame the sample at `127.0.0.1` from `localhost` (`/frames`, `/frames/inside`) and prove both directions, the dropped origins and the unframed page in Chromium with `frame-messages.spec.ts`.

## 3. The docs

- [x] 3.1 Document the channel in the `WebFrame` section of the wiki's Components page and `IFrameHost` on the Capabilities page, in all five languages, and compile the snippets in `WikiClaimsCompile`.
- [x] 3.2 Write the ledger entry under `docs/ledger/`, citing #2078.

## 4. Hardening

- [x] 4.1 Write `frame-ancestors 'self'` and the frame hosts on every page when no enforcing policy carries them (`FrameHosts`), and refuse a plain `http` frame host off the loopback outside Development. Verify `FrameHostTests`.
- [x] 4.2 Refuse a `WebFrame` that talks without `SameOrigin` or to a document handed over whole, in `WebLoweringVisitor` and `lowering.ts`, pinned against `web-frame-channel.fixture.json`. Verify `WebFrameRealizerTests` and `frame-channel.spec.ts`.
