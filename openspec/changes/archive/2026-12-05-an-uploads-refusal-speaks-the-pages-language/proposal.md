## Why

Closes #2026, a Bug under the epic #206. An upload the policy refuses said why in English, whatever the page's
language. A person on a European Portuguese back office who picked iPhone ProRAW photographs (`IMG_4972.dng`) read each
row of the `FileUpload` say "Only .jpg, .jpeg, .png, .webp files are accepted here.", beside the area's buttons and
labels, which `SdkStrings` already gave in Portuguese, and a size refused was written in bytes ("larger than the
26214400 bytes accepted here") where the area's own hint said "up to 25 MB". `UploadPolicy.RefusalOf` built both
refusals as interpolated English, `Upload.Error` carried that text to the row, and the server's check of the same policy
answered with it too. An app that wanted Portuguese wrote its own upload area to say it.

## What Changes

- **The policy answers the rule, not a sentence.** `UploadPolicy.RefusalOf(fileName, size)` answers an `UploadRefusal?`,
  `Format` or `Size`, a new enum of the vocabulary, in the same order as before: the format first, then the size. The
  vocabulary has no catalogue, so it holds no words of any language. **BREAKING**: it answered a `string?`. Migration:
  say the refusal with `SdkStrings.UploadRefused(policy, refusal)`, or with the app's own words for each value.
- **A failed upload names its refusal.** `Upload.Refusal` is the policy's answer for the file once the upload failed,
  null otherwise; every target asks the policy before it sends, so a file the policy refuses is one that failed for
  that reason alone. **BREAKING**: a refused upload's `Error` is null, since it has no words of its own; `Error` keeps
  the server's and the connection's reasons. Migration: show `Refusal` through `SdkStrings.UploadRefused` where `Error`
  was shown.
- **The words are the SDK's.** `SdkStrings.UploadRefusedFormat(formats)`, `SdkStrings.UploadRefusedSize(size)` and
  `SdkStrings.UploadRefused(policy, refusal)`, in English, European Portuguese, Brazilian Portuguese and Spanish, the
  languages `SdkResources` keeps. The formats are named as the area's hint names them ("STL, OBJ") and the size in
  the hint's unit ("25 MB"): both come from the same two helpers the hint is written with.
- **`FileUpload` says them.** A refused file's row and the live region's announcement say the refusal in the page's
  culture, on the web through the culture's catalogue and on the server and Photon through the `ResourceManager`.
- **The server says the same words.** The upload endpoint answers a refused creation (415 for the format, 413 for the
  size) with `SdkStrings.UploadRefused` under the request's culture. The page names its culture in the creation's
  address, in the query keys ASP.NET's `QueryStringRequestCultureProvider` reads, as a Server Action's call already
  does (#580): the runtime's `addressInCulture` is now one helper both use.
- **The engine holds no size of its own.** The protocol's engine was handed the largest policy's size, and refused a
  file past it before the policy was asked, in its own English ("Header Upload-Length exceeds the server's max file
  size."), so the size refusal of the app's largest policy never reached the page in its words. Every creation states
  its size (a deferred length is not offered) and its policy weighs it, so the limit goes; the endpoint's OPTIONS no
  longer announces `Tus-Max-Size`, which the SDK's client never read.
- **The Server references `Components`.** The host says the SDK's words, so it reads them where they live; the edge is
  in `AssemblyLayeringTests` and `docs/ARCHITECTURE-AUDIT.md`. The rule the table protects holds: `Web`, the realizer,
  knows no component.

## Capabilities

### Modified Capabilities

- `file-uploads`: a refusal is a value the policy answers and the page and the server say in the page's culture, and
  the creation names the page's culture.

## Impact

- Public surface: `Primitives` gains `UploadRefusal` and `Upload.Refusal`, and `UploadPolicy.RefusalOf` changes its
  return type; `Components` gains `SdkStrings.UploadRefused`, `UploadRefusedFormat` and `UploadRefusedSize`. The
  developer surface outside C# does not move.
- Parts reached: the vocabulary, the component library and its catalogue in four languages, the Server and its
  references, the runtime's `UploadPolicy` and `Upload` twins and its culture helper, the transpiled `FileUpload` and
  `SdkStrings` the runtime embeds, the generated enum unions and neutral strings. No Photon shell has an upload
  transport yet; Photon's `FileUpload` reads the same `ResourceManager` the server does.
- Principles: 3 (localization through `.resx`, a typed accessor and satellite assemblies, never a JavaScript catalogue:
  the server reads the `ResourceManager`, not the culture's JSON), 4 (written once: the row's words and the server's
  come from one method), and the preview's rule that a signature widens and the old one goes.
