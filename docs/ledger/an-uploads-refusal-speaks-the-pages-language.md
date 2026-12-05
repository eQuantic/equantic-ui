- **2026-12-05 · An upload's refusal says why in the page's language**: a Bug under #206
  ([#2026](https://github.com/eQuantic/equantic-ui/issues/2026)). A European Portuguese back office read each
  refused photograph's row say "Only .jpg, .jpeg, .png, .webp files are accepted here.", beside an area the SDK
  already spoke Portuguese in, and the size in bytes where the area's hint said megabytes: `UploadPolicy.RefusalOf`
  wrote both refusals as English sentences. It answers the rule now, an `UploadRefusal` (`Format` or `Size`),
  `Upload.Refusal` names it on a failed upload, and the words are `SdkStrings.UploadRefused` in English, European
  and Brazilian Portuguese and Spanish, with the formats and the size named as the hint names them. The row says
  them, and the server answers a refused file with the same words under the request's culture, which the page names
  in the creation's address as a Server Action's call does: the Server references `Components` for them, an edge
  `docs/ARCHITECTURE-AUDIT.md` records. The protocol's engine no longer holds the largest policy's size, which
  refused a file past it in its own English before the policy was asked. A refused upload's `Error` is null, since
  it has no words of its own.
