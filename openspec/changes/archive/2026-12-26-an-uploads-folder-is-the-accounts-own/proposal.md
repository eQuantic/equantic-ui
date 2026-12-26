# An uploads' folder is the account's own

## Why

An app that names no `Eq:Uploads:Folder` keeps what it receives under the system's temporary folder, which on Linux is one
folder for every account of the machine (#3009). The server created its own with the default permissions, so what people
sent could be read by other accounts until it expired. The folder between the temporary one and the app's belonged to the
account that ran an app first, so an app of another account started, logged where it keeps its uploads, and failed every
one of them.

## Prior art

- **ASP.NET Core** keeps Data Protection's keys on disk with permissions of their own on Unix: `FileSystemXmlRepository`
  creates each file readable by its account alone. Its default folder is under the account's home, which suits a key that
  lasts, not a staging area.
- **.NET** creates a temporary folder private to the account (`Directory.CreateTempSubdirectory`), under a random name that
  the next start of the app could not find.
- **Flutter** and **.NET MAUI** run in an app's own container, whose temporary folder nobody else reads. A server has no
  such container, so it makes the folder private itself.

## What Changes

- The default folder is the account's and the app's, `equantic-uploads-<account>-<app>`, in the temporary folder itself.
  On Unix it is created for its account alone, and one that an earlier run left open is closed.
- A default folder that belongs to another account, or that is a link, stops the app at start and names the setting.
- A folder the app names is created private when the server creates it. One that is there keeps its permissions, which the
  app's owner set, for a scanner of another account for instance.

## Impact

- Spec: `file-uploads`, "The upload folder is a staging area", modified.
- Code: `FolderUploadStorage`, and the words of `UploadsOptions.Folder`.
- An app on the default folder starts with an empty one after the upgrade, and what was staged in the old one is not read
  again. The Upgrading page says so.
- An app that runs as root can take over any account's folder, so the check of whose it is does not hold for it. Such an
  app names its folder.
