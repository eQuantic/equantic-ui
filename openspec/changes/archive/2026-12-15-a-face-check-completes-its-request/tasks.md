# Tasks

## 1. Every answer is read to its end

- [x] 1.1 `declareFamily` reads each file's `HEAD` answer to its end before it judges the file by its status, and
      judges an answer it cannot read by its status

## 2. Held by tests

- [x] 2.1 `face-declarations.spec.ts`: every file's answer is read to its end, the missing file's too (fails with
      main's runtime), and an answer that cannot be read is judged by its status
- [x] 2.2 `every-route.spec.ts` passes in Chromium on `/sheet-goldens` reached by a link, with its watcher unchanged,
      and fails on main
