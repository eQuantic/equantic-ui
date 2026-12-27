## MODIFIED Requirements

### Requirement: The server refuses what a policy does not accept

A creation SHALL name its policy, its file and its type in its metadata (`policy`, `filename`, `filetype`) and state its size. The server SHALL refuse it, with a short reason as the body, and keep nothing of it: 400 for a policy it does not accept or none named and for a file not named, 401 for a visitor under a policy that requires a signed-in person, 415 for a file whose name ends in none of the policy's extensions (compared without case; a policy without filters accepts any file), 413 for a size past the policy's largest, and 429 when the owner already has the unfinished uploads `Eq:Uploads:MaxUnfinished` allows, with `Retry-After: 5`, since that limit frees itself as the owner's uploads finish. The body of a 415 and of a 413 for the policy's size SHALL be `SdkStrings.UploadRefused(policy, refusal)` under the request's culture, the words the page's row says, for every policy, the largest of the app's included; the others SHALL be in English. A deferred length and a concatenation SHALL NOT be accepted.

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

### Requirement: The upload folder is a staging area

The uploads SHALL be kept by the app's `IUploadStorage`, by default one that keeps them in the folder `Eq:Uploads:Folder` names (a relative one under the content root; by default one of the app's own under the system's temporary folder, logged at start). `Eq:Uploads:Expiry` SHALL say how long an upload is kept from the moment it starts, and the server SHALL remove every upload past its expiry, finished or not, its bytes and its record, from whatever storage keeps it, when it starts and every ten minutes after.

#### Scenario: Expired, finished or not

- **WHEN** a finished and an unfinished upload are a day and ten minutes old
- **THEN** the folder holds neither's bytes nor record, a HEAD to the unfinished one is answered 404, and binding the finished one is answered 404

### Requirement: Another site's page cannot upload

The upload endpoint SHALL refuse with 403 a request whose `Origin`, or whose `Sec-Fetch-Site` when it sends no `Origin`, names another site, by the rule and the allowed origins of the Server Actions (`Eq:ServerActions:AllowedOrigins`).

#### Scenario: A creation from another site

- **WHEN** a request with `Origin: https://evil.example` creates an upload, or sends a part to one, carrying the owner's cookie
- **THEN** it is answered 403, and the folder and the upload's offset are unchanged

#### Scenario: An origin the app allows

- **WHEN** the app allows `https://admin.example` for its actions and a request from it creates an upload
- **THEN** the upload is created

### Requirement: The uploads a server keeps are bounded

The server SHALL bound the uploads it keeps, finished or not, until they expire: per owner by
`MaxUploadsPerOwner` and `MaxBytesPerOwner`, and for the whole store by `MaxTotalUploads` and
`MaxTotalBytes`, all read from `Eq:Uploads`. A creation past a limit on uploads SHALL be refused with
429, and one past a limit on bytes with 413, each naming the limit. A limit below 1 SHALL stop the app at
start, and so SHALL a policy that accepts a file larger than a byte limit.

#### Scenario: A script that keeps no cookie

- **WHEN** the store keeps at most 3 uploads, and four browsers that send no cookie each upload a file
- **THEN** the fourth creation is refused with 429, and the store keeps three

#### Scenario: A finished upload counts

- **WHEN** an owner may keep two uploads and has finished two
- **THEN** a third is refused with 429, and once one is deleted a third is created
