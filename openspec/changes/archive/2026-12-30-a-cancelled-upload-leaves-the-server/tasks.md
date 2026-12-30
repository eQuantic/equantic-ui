## 1. A cancelled upload leaves the server

- [x] 1.1 The runtime asks again for a removal, over the rule and the pauses of a part
- [x] 1.2 A pause and a cancel let the creation end: a cancelled upload is removed then, and a paused one is gone on with
- [x] 1.3 Prove it in `upload.spec.ts`, each case failing on main, and in Chromium against the real endpoint over a slow
  line (`uploads.spec.ts`), where the server's own answer to the first removal is 423

## 2. A page waits for an upload's end

- [x] 2.1 `Upload.WaitForEndAsync` in the vocabulary, and on the runtime's twin
- [x] 2.2 Prove it on the C# side (`UploadWaitForEndTests`), in the browser's (`upload.spec.ts`), and on the sample's
  `/uploads` page, transpiled by eqc, in Chromium

## 3. The docs

- [x] 3.1 The wiki's Uploads page in its five languages, a ledger entry citing #3387 and #3388, and the company site searched
- [x] 3.2 Validate with `openspec validate --all --strict` and archive the change into `openspec/specs/file-uploads`
