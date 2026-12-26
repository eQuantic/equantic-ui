## MODIFIED Requirements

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
