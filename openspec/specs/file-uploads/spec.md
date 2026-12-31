# file-uploads Specification

## Purpose
How files reach an app's server: sent by a page through `IUploads` or the `FileUpload` component, in resumable parts under a policy the app declares and the page checks first, kept for their owner alone in a staging folder that expires, and handed to a Server Action as an `UploadedFile` it reads as a stream.

## Requirements

### Requirement: An app accepts uploads under the policies it declares

An app SHALL accept uploads by calling `UseUploads` on `AddUI` with the `UploadPolicy` values it declares in C#, and `MapUI` SHALL then map the upload endpoint at `/api/_equantic/uploads`, which speaks the tus 1.0 protocol. No public type of the SDK SHALL name the protocol or its library. Two different policies of one name SHALL be refused when the app configures them.

#### Scenario: A file sent in parts reaches the server

- **WHEN** an app accepts a policy named `models` and a browser creates an upload of 2 500 bytes under it, then sends three parts at their offsets
- **THEN** each part is answered 204, and a HEAD answers an offset of 2 500

#### Scenario: Two policies of one name

- **WHEN** an app accepts a policy named `models` and then another policy named `models`
- **THEN** `AddUI` throws an `ArgumentException` naming `models`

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

### Requirement: An upload is its owner's alone

The owner of an upload SHALL be the signed-in person, by `ClaimTypes.NameIdentifier` or else `sub`, or else the browser, by a random id the server writes into the `eq-uploads` cookie (HttpOnly, SameSite=Lax, Secure over HTTPS, path `/`, with the uploads' expiry as its lifetime, written again by each upload the browser starts). A request SHALL speak for the owner as the signed-in person or as the browser whose cookie started the upload, so a visitor who signs in goes on with it in the same browser. Only the owner SHALL continue an upload, ask for its offset, delete it or receive it in a Server Action, and another request SHALL be answered 403 without changing it. The server SHALL keep each upload's record in its storage beside its bytes, so the same holds after a restart and on every instance that shares the storage.

#### Scenario: Another browser

- **WHEN** a browser has sent 60 of an upload's 100 bytes, and another browser sends HEAD, PATCH and DELETE to it
- **THEN** each is answered 403, and the owner's HEAD still answers 60

#### Scenario: After a restart

- **WHEN** a server is stopped with an upload half sent, and a new server starts over the same folder
- **THEN** a stranger's HEAD is answered 403, and the owner's cookie continues the upload and receives it whole

#### Scenario: A visitor signs in halfway

- **WHEN** a visitor sends 60 of 100 bytes and then, signed in, the same browser sends the rest and calls the action
- **THEN** the upload continues and the action receives it whole, while the same person signed in on another browser is answered 403

### Requirement: A Server Action receives an uploaded file

A Server Action parameter of type `UploadedFile` SHALL be bound from the upload's `id` in the page's argument, and every other member SHALL be the server's record of it. The server SHALL bind it only for the request's owner and only once its last byte has arrived, and otherwise SHALL answer with the actions' failure shape before the action runs: 403 for another owner, 404 for an id it never gave or an upload past its expiry, 409 for an unfinished upload. `OpenRead` SHALL stream the content from where the server keeps it, and `Delete` SHALL remove the upload's bytes and record. On a value the page built, both SHALL throw `InvalidOperationException`, and client code calling either SHALL be refused at the build (EQ2010).

#### Scenario: The bytes, as uploaded

- **WHEN** a Server Action takes `UploadedFile model` and reads `await model.OpenRead()` whole, and the page passes the upload's id with a forged name and size beside it
- **THEN** the action reads the exact bytes sent, and the name, type, size and policy the upload was created with

#### Scenario: Not finished

- **WHEN** a page passes an upload whose 20 bytes have arrived 10
- **THEN** the answer is 409, "The upload is not finished yet.", and the action does not run

### Requirement: The upload folder is a staging area

The uploads SHALL be kept by the app's `IUploadStorage`, by default one that keeps them in the folder `Eq:Uploads:Folder` names (a relative one under the content root; by default one of the account's and the app's own in the system's temporary folder, logged at start). `Eq:Uploads:Expiry` SHALL say how long an upload is kept from the moment it starts, and the server SHALL remove every upload past its expiry, finished or not, its bytes and its record, from whatever storage keeps it, when it starts and every ten minutes after.

On Unix, a folder the server creates SHALL be readable by the account that runs the app alone, and so SHALL the default folder when an earlier run left it open. A folder the app names that is already there SHALL keep its permissions. A default folder that is not the account's own SHALL stop the app at start, naming the setting.

#### Scenario: Expired, finished or not

- **WHEN** a finished and an unfinished upload are a day and ten minutes old
- **THEN** the folder holds neither's bytes nor record, a HEAD to the unfinished one is answered 404, and binding the finished one is answered 404

#### Scenario: Two accounts run the same app on one machine

- **WHEN** two accounts of a Linux machine each run an app that names no folder
- **THEN** each keeps its uploads in a folder of its own, which the other cannot read

#### Scenario: A named folder that is there

- **WHEN** `Eq:Uploads:Folder` names a folder a group may read
- **THEN** the group may still read it after the app starts

### Requirement: Another site's page cannot upload

The upload endpoint SHALL refuse with 403 a request whose `Origin`, or whose `Sec-Fetch-Site` when it sends no `Origin`, names another site, by the rule and the allowed origins of the Server Actions (`Eq:ServerActions:AllowedOrigins`).

#### Scenario: A creation from another site

- **WHEN** a request with `Origin: https://evil.example` creates an upload, or sends a part to one, carrying the owner's cookie
- **THEN** it is answered 403, and the folder and the upload's offset are unchanged

#### Scenario: An origin the app allows

- **WHEN** the app allows `https://admin.example` for its actions and a request from it creates an upload
- **THEN** the upload is created

### Requirement: A page sends a file in resumable parts

`IUploads.Start(file, policy)` SHALL answer at once with an `Upload` that sends the `PickedFile` to the upload endpoint under the policy, in parts of at most 8 MB, and SHALL report its `State`, its `Sent` bytes, counting the part in flight, and its `Size`. The uploads one page starts SHALL send at most three files at a time: the others SHALL stay `Waiting`, and SHALL start in the order they were started as one of the three completes, fails, is paused or is cancelled, or, for one paused or cancelled while the server creates it, once the server answers that creation or ten seconds passed without an answer. Until the server first answers one of them, they SHALL go one at a time, so the cookie that names a visitor's browser is written once, by the first. Once the last byte arrived its `State` SHALL be `Completed` and its `Result` an `UploadedFile` whose id is the last segment of the upload's address, and the upload SHALL forget the address it remembered. `Subscribe` SHALL call its listener on every change from then on and stop when disposed.

#### Scenario: Three parts

- **WHEN** a page starts a file of 20 bytes under a policy that accepts it, with parts of 8 bytes
- **THEN** the browser creates the upload with `Upload-Length: 20` and the policy, the file's name and its type in `Upload-Metadata`, sends parts at the offsets 0, 8 and 16, and the upload completes with an `UploadedFile` of size 20 under the policy's name

#### Scenario: More files than the page sends at once

- **WHEN** a page starts five files at once
- **THEN** no creation arrives while three uploads are unfinished, the creations arrive in the order the files were started, and all five complete

#### Scenario: A visitor's first files

- **WHEN** a visitor with no upload cookie drops seven files on a page
- **THEN** the second creation is sent only once the first is answered, and all seven complete for the same browser

#### Scenario: A visitor's first file, cancelled as it is created

- **WHEN** a visitor with no upload cookie starts two files and cancels the first before the server answers its creation
- **THEN** the second creation is sent only once the first is answered, the first upload is removed, and the second completes

### Requirement: A policy refuses a file before a byte is sent

`UploadPolicy.RefusalOf(fileName, size)` SHALL answer the `UploadRefusal` of the first rule the file breaks, `Format` and then `Size`, or null when the policy accepts it, and `UploadPolicy.Accepts(fileName)` SHALL answer whether its name ends in one of the policy's extensions without regard to case. The browser SHALL answer them as .NET does. `Start` SHALL ask the policy first and, for a file it refuses, answer an upload that has `Failed`, sent nothing and has a null `Error`. `Upload.Refusal` SHALL answer the policy's refusal of the file once the upload has failed, and null while it has not or when the policy accepts the file. `SdkStrings.UploadRefused(policy, refusal)` SHALL say a refusal in the current UI culture, in every language `SdkResources` keeps, naming the formats as the area's hint names them and the size in the hint's unit.

#### Scenario: Not one of the formats

- **WHEN** a page starts `setup.exe` under a policy of `stl` and `obj`
- **THEN** the upload has failed with the refusal `Format` and no `Error`, and the endpoint received no request

#### Scenario: The words in each language

- **WHEN** a policy of `jpg`, `jpeg`, `png` and `webp` up to 25 MB is refused for its format and for its size, in `pt-PT`
- **THEN** `SdkStrings.UploadRefused` says "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP." and "O ficheiro tem mais de 25 MB, o máximo aceite aqui."

### Requirement: An interrupted part is sent again from where the server stands

A part that is not answered, or answered with a server error, an offset conflict (409) or a lock (423), SHALL be sent again after a pause of 0, 1, 3, 5 and then 10 seconds, each try asking the server's offset first, and past the last pause the upload SHALL fail with "The connection to the server was lost." A creation answered 429 with `Retry-After` SHALL stay `Waiting` and be tried again after that many seconds, for up to ten minutes, and then fail with the server's reason. Any other refusal SHALL fail the upload at once with the server's reason as its `Error`.

#### Scenario: A part that failed

- **WHEN** the first part gets no answer and the next is answered 503
- **THEN** the browser asks the offset before each new try, and the upload completes with the server holding every byte once

#### Scenario: A limit that frees itself

- **WHEN** the creation is answered 429 with `Retry-After: 5` and "At most 3 uploads may be unfinished at a time.", and the next creation is answered 201
- **THEN** the upload is `Waiting` in between, creates its upload five seconds later, and completes

#### Scenario: The server refuses

- **WHEN** the creation is answered 429 with "At most 100 uploads may be kept at a time." and no `Retry-After`
- **THEN** the upload has failed with that reason and nothing more was sent

### Requirement: A reloaded page goes on with the same file

The browser SHALL remember an unfinished upload's address under the policy and the file's name, size and date, and starting the same file under the same policy again SHALL ask the server's offset and send only the rest. An address the server answers 403, 404 or 410 for SHALL be forgotten and the file started over. A pause SHALL stop sending, and a resume SHALL go on from the server's offset. A pause while the server creates the upload SHALL let the creation end and remember the address it answers, and a resume SHALL go on with that upload and create no other, whether the creation was answered by then or not. A creation not answered within ten seconds of the pause SHALL be given up, and a resume SHALL create the upload again. A late answer SHALL NOT replace the address the browser remembers for the same file started again.

#### Scenario: Reloaded halfway

- **WHEN** a page sent the first part of a file and is gone, and the same file is started again
- **THEN** the browser asks the offset of the remembered upload, creates none, and sends from that offset to the end

#### Scenario: Paused while it is created

- **WHEN** a page pauses an upload the server has made and not answered yet, and resumes it
- **THEN** the server received one creation, and the upload completes with every byte held once

### Requirement: A cancelled upload is removed

`Cancel` SHALL stop the part in flight, set the state to `Cancelled` at once, forget the address, and ask the server to delete the upload. While the server answers 409, 423 or a server error, or does not answer, the browser SHALL ask again after a pause of 0, 1, 3, 5 and then 10 seconds, and past the last leave the upload to its expiry. Any other answer SHALL end it. A cancel while the server creates the upload SHALL let the creation end, for at most ten seconds, and then ask the server to delete what it made, leaving alone the address the browser remembers for the same file started again.

#### Scenario: Cancelled after a part

- **WHEN** a page cancels an upload after its first part arrived
- **THEN** the server receives a DELETE for it and holds nothing of it

#### Scenario: Cancelled while the server takes a part

- **WHEN** a page cancels an upload over a line that is still delivering the part to the server, which answers the first DELETE 423
- **THEN** the browser asks again until the server answers 204, and a HEAD for the upload answers 404

#### Scenario: Cancelled while it is created

- **WHEN** a page cancels an upload the server has made and not answered yet
- **THEN** the upload is `Cancelled` at once, and once the creation is answered the server receives a DELETE for it and holds nothing of it

#### Scenario: Cancelled in a creation nobody answers

- **WHEN** a visitor's first file is cancelled over a connection that dropped without closing, and another file is started
- **THEN** the other file is created once ten seconds passed

#### Scenario: Started again while the first creation is unanswered

- **WHEN** a page cancels or pauses a file as it is created, starts the same file again, and the first creation is answered last
- **THEN** the browser still remembers the address of the second upload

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

### Requirement: The server says what an uploaded file is

An uploaded file's type SHALL be the one its extension names, never the device's. Its name SHALL keep no
folder, no control character and no character a file system refuses, SHALL never be `.` or `..`, and
SHALL not be a name Windows keeps for a device. A folder under the web root SHALL stop the app at start,
and the owner's cookie SHALL be `Secure` but for plain HTTP to this machine, or in the Development environment.

#### Scenario: A page uploaded as a picture

- **WHEN** a file named `page.png` is uploaded with the device's type `text/html`
- **THEN** the action that receives it reads `image/png`

### Requirement: An app chooses where its uploads are kept

An app SHALL choose where its uploads are kept with `UseUploads(uploads => uploads.UseStorage<TStorage>())`, `TStorage` an `IUploadStorage` registered as a singleton, and without it the server SHALL keep them in the folder. Every request of an upload (its creation, its parts, its offset, its deletion) and the Server Action that receives it SHALL be served from the storage, so several instances over one storage serve one upload whichever instance each request reaches, and the limits SHALL be counted from it. The server SHALL hand the storage only the ids it gives, and SHALL answer any other id as an upload that does not exist without asking the storage. No type of the seam SHALL name the protocol or its library.

#### Scenario: Two instances over one storage

- **WHEN** two instances of an app use one storage, a browser creates an upload on the first, sends its parts to the second, asks its offset on the first, and a Server Action on the second receives it
- **THEN** every request is answered as on one instance, and the action reads the exact bytes sent

#### Scenario: The limits across instances

- **WHEN** two instances use one storage, an owner may keep two uploads and has created one on each
- **THEN** a third creation on either instance is answered 429

#### Scenario: An id the server never gave

- **WHEN** a request names the upload `..%2Fsecret` or any id that is not 32 lowercase hexadecimal digits
- **THEN** it is answered 404, and the storage is never asked for it

### Requirement: A storage appends only where the content stands

`IUploadStorage.AppendAsync(id, offset, content)` SHALL add the content only when `offset` is the length the storage holds for the upload, and SHALL otherwise keep nothing and answer 0. The default storage SHALL hold to it.

#### Scenario: A part for an offset already passed

- **WHEN** the default storage holds 10 bytes of an upload and is asked to append 5 bytes at the offset 5
- **THEN** it answers 0 and still holds the same 10 bytes

### Requirement: A page names its culture to the upload endpoint

The browser SHALL create an upload at the endpoint's address with the page's format culture in the `culture` query key and its UI culture in `ui-culture`, as a Server Action's call names them, and SHALL name none when the page has no culture installed. The parts SHALL go to the address the server's `Location` answers.

#### Scenario: A European Portuguese page

- **WHEN** a page whose culture is `pt-PT` starts a file the policy accepts
- **THEN** the creation is sent to `/api/_equantic/uploads?culture=pt-PT&ui-culture=pt-PT`, and its parts to the upload's own address

### Requirement: A page waits for an upload's end

`Upload.WaitForEndAsync(cancellationToken)` SHALL answer the upload's `Result` once it is `Completed`, and null once it is `Failed` or `Cancelled`. It SHALL go on waiting while the upload is `Waiting`, `Sending` or `Paused`. An upload that has already ended SHALL be answered at once, whatever the token says. Otherwise a cancelled token SHALL end the wait with an `OperationCanceledException` and leave the upload as it stands. The browser SHALL answer as .NET does.

#### Scenario: One step of a page's own work

- **WHEN** a page starts a file its policy accepts and awaits `WaitForEndAsync`
- **THEN** the await answers the `UploadedFile` once the last byte arrived, and a Server Action receives it

#### Scenario: Refused by the policy

- **WHEN** a page starts `setup.exe` under a policy of `stl` and awaits `WaitForEndAsync`
- **THEN** the await answers null, and nothing was sent

#### Scenario: Paused and resumed

- **WHEN** a page awaits an upload, which is paused, resumed and completes
- **THEN** the await answers once, with the `UploadedFile`

#### Scenario: The page stops waiting

- **WHEN** the token a page awaits an upload with is cancelled while the file is being sent
- **THEN** the await throws an `OperationCanceledException`, and the upload goes on and completes
