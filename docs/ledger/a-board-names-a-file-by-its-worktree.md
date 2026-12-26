- **2026-12-22 · A board that read a linked repository by its text**: the pipeline's board showed a file by its whole path
  when the repository was opened through a symbolic link, and its own self-test failed on every Mac, whose temporary folder
  is reached through one, while CI, on Linux, passed. Git lists a worktree by its real path, and the two were compared as
  text. Each folder above the file is compared with the worktree as a folder now, and the self-test goes through a link of
  its own, so Linux fails without the fix too ([#2657](https://github.com/eQuantic/equantic-ui/issues/2657)).
