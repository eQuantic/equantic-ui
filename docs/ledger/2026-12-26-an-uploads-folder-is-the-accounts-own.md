- **2026-12-26 · An uploads' folder is the account's own.** An app that named no folder kept what people sent under the
  system's temporary folder, which on Linux is every account's: other accounts could read it, and an app of a second
  account failed every upload, since the folder above belonged to the first. The default folder is now the account's and
  the app's, private on Unix, and the app stops at start when it belongs to somebody else. A folder the app names is
  created private, and keeps its permissions when it is there
  ([#3009](https://github.com/eQuantic/equantic-ui/issues/3009)).
