## MODIFIED Requirements

### Requirement: The server refuses what a policy does not accept

A creation SHALL name its policy, its file and its type in its metadata (`policy`, `filename`, `filetype`) and state its size. The server SHALL refuse it, with a short reason as the body, and keep nothing of it: 400 for a policy it does not accept or none named and for a file not named, 401 for a visitor under a policy that requires a signed-in person, 415 for a file whose name ends in none of the policy's extensions (compared without case; a policy without filters accepts any file), 413 for a size past the policy's largest, and 429 when the owner already has the unfinished uploads `EQuantic:Uploads:MaxUnfinished` allows, with `Retry-After: 5`, since that limit frees itself as the owner's uploads finish. The body of a 415 and of a 413 for the policy's size SHALL be `SdkStrings.UploadRefused(policy, refusal)` under the request's culture, the words the page's row says, for every policy, the largest of the app's included; the others SHALL be in English. A deferred length and a concatenation SHALL NOT be accepted.

#### Scenario: Too large

- **WHEN** a browser creates an upload of 11 bytes under a policy whose largest size is 10, naming no culture
- **THEN** the answer is 413, its body reads "The file is larger than the 10 B accepted here.", and the folder holds no file

#### Scenario: Not one of the formats

- **WHEN** a browser creates an upload of `setup.exe` under a policy of `stl`, `obj` and `3mf`, naming no culture
- **THEN** the answer is 415 and its body reads "Only STL, OBJ, 3MF files are accepted here."

#### Scenario: In the page's culture

- **WHEN** an app localizes its requests in `en` and `pt-PT`, and a browser creates an upload of `IMG_4972.dng` under a policy of `stl`, `obj` and `3mf` at `/api/_equantic/uploads?culture=pt-PT&ui-culture=pt-PT`
- **THEN** the answer is 415 and its body reads "Aqui só se aceitam ficheiros STL, OBJ, 3MF."

#### Scenario: Past the largest policy

- **WHEN** the largest of an app's policies takes 1 MB, and a browser creates an upload of 1 048 577 bytes under it at an address that names `pt-PT`
- **THEN** the answer is 413 and its body reads "O ficheiro tem mais de 1 MB, o máximo aceite aqui."

#### Scenario: Unfinished uploads at once

- **WHEN** `MaxUnfinished` is 3 and one signed-in person sends twelve creations at once
- **THEN** exactly three are created and nine are answered 429, each with `Retry-After: 5`

### Requirement: A policy refuses a file before a byte is sent

`UploadPolicy.RefusalOf(fileName, size)` SHALL answer the `UploadRefusal` of the first rule the file breaks, `Format` and then `Size`, or null when the policy accepts it, and `UploadPolicy.Accepts(fileName)` SHALL answer whether its name ends in one of the policy's extensions without regard to case. The browser SHALL answer them as .NET does. `Start` SHALL ask the policy first and, for a file it refuses, answer an upload that has `Failed`, sent nothing and has a null `Error`. `Upload.Refusal` SHALL answer the policy's refusal of the file once the upload has failed, and null while it has not or when the policy accepts the file. `SdkStrings.UploadRefused(policy, refusal)` SHALL say a refusal in the current UI culture, in every language `SdkResources` keeps, naming the formats as the area's hint names them and the size in the hint's unit.

#### Scenario: Not one of the formats

- **WHEN** a page starts `setup.exe` under a policy of `stl` and `obj`
- **THEN** the upload has failed with the refusal `Format` and no `Error`, and the endpoint received no request

#### Scenario: The words in each language

- **WHEN** a policy of `jpg`, `jpeg`, `png` and `webp` up to 25 MB is refused for its format and for its size, in `pt-PT`
- **THEN** `SdkStrings.UploadRefused` says "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP." and "O ficheiro tem mais de 25 MB, o máximo aceite aqui."

### Requirement: FileUpload is the area, the button and a row per file

`FileUpload` SHALL draw a drop area and a button that asks the picker for the policy's filters, start an upload under its policy for every file chosen or dropped (one when `multiple` is false), draw a row per file with its name, its state, a progress bar labelled with the file, its pause, resume and cancel controls and why it failed, announce in a live region each file that arrived or failed, and hand each arrival to `onCompleted` once. Why a refused file failed SHALL be `SdkStrings.UploadRefused` for its `Refusal`, in the page's culture, and otherwise the upload's `Error`. Its first build SHALL be the server's, and it SHALL be enabled only once mounted where both `IFilePicker` and `IUploads` are available.

#### Scenario: A file of three parts through the sample

- **WHEN** a person chooses a file of 20 MB on the sample's `/uploads` page
- **THEN** the page creates one upload and sends three parts, and the Server Action answers the file's exact length and SHA-256

#### Scenario: A refused file on a European Portuguese page

- **WHEN** a person on a `pt-PT` page chooses `IMG_4972.dng` in an area whose policy takes `jpg`, `jpeg`, `png` and `webp`
- **THEN** its row reads "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP." and nothing is sent

#### Scenario: Where nothing can be sent

- **WHEN** the area is built without an `IUploads`, or before it is mounted
- **THEN** its button is disabled and its drop area is off

## ADDED Requirements

### Requirement: A page names its culture to the upload endpoint

The browser SHALL create an upload at the endpoint's address with the page's format culture in the `culture` query key and its UI culture in `ui-culture`, as a Server Action's call names them, and SHALL name none when the page has no culture installed. The parts SHALL go to the address the server's `Location` answers.

#### Scenario: A European Portuguese page

- **WHEN** a page whose culture is `pt-PT` starts a file the policy accepts
- **THEN** the creation is sent to `/api/_equantic/uploads?culture=pt-PT&ui-culture=pt-PT`, and its parts to the upload's own address
