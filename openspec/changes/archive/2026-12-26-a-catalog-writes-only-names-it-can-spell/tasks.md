## 1. The catalogs write the names they can hold

- [x] 1.1 One type writes a file's path into generated code and build lines, and refuses the ones it cannot hold
- [x] 1.2 `VectorCatalog` and `FontCatalog` use it, and leave a refused file out, saying so on one line
- [x] 1.3 Every line eqicon writes with a path goes through it
- [x] 1.4 Proof: the catalog tests write such files on disk, parse the generated class with Roslyn and hold its
      members, seen failing first
