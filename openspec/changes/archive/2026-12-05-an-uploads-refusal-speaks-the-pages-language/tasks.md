## 1. The refusal is a value

- [x] 1.1 `UploadRefusal` (`Format`, `Size`) in the vocabulary, `UploadPolicy.RefusalOf` answering it, and `Upload.Refusal`
  computed from the policy once the upload failed; the runtime's twins answer the same, and the enum's union is generated
- [x] 1.2 The conformance suite answers each refusal and its order on both sides

## 2. The SDK's words

- [x] 2.1 `UploadRefusedFormat` and `UploadRefusedSize` in `SdkResources` in English, European and Brazilian Portuguese and
  Spanish, and `SdkStrings.UploadRefused` naming the formats and the size as the area's hint does
- [x] 2.2 `FileUpload`'s row and announcement say the refusal; the transpiled `FileUpload` and `SdkStrings` and the neutral
  strings the runtime embeds are regenerated
- [x] 2.3 Prove it on the C# side (`UploadRefusalCultureTests`: the area drawn in pt-PT, pt-BR, es and en through the
  `ComponentTester`) and in the browser's (`file-upload.spec.ts`: the row over a pt-PT catalogue), each failing on main

## 3. The server's answer

- [x] 3.1 The Server references `Components`, and the endpoint answers a refused creation with `SdkStrings.UploadRefused`
  under the request's culture; the layering table and `docs/ARCHITECTURE-AUDIT.md` say why
- [x] 3.2 The protocol's engine holds no size of its own, which refused a file past the largest policy in its English
  before the policy was asked
- [x] 3.3 The runtime names the page's culture in the creation's address through the helper a Server Action's call uses
- [x] 3.4 Prove it against the real endpoint (`UploadsTests`: pt-PT, pt-BR, es and en), failing on main

## 4. The docs

- [x] 4.1 The wiki's Uploads page in its five languages, and a ledger entry citing #2026 as a file of its own
- [x] 4.2 The full local suites, then validate with `openspec validate --all --strict` and archive the change into
  `openspec/specs/file-uploads`
