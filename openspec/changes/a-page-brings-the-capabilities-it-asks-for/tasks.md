# Tasks

## 1. The runtime

- [x] 1.1 `CAPABILITIES`, each an entry of the set named after its class, and `Upload` an entry of its own
- [x] 1.2 The boot registers nothing, and no module every page downloads exports one
- [x] 1.3 A spec builds each capability as a page does and is handed the same one twice

## 2. The compiler

- [x] 2.1 `BrowserServices.Key` writes the class that answers a capability of the SDK's
- [x] 2.2 The set's build carries the list to the manifest, and eqc reads it there
- [x] 2.3 The library's compiler reads the list from the runtime's source

## 3. The proof

- [x] 3.1 The compiler's cases: a page, a context, a service of the app's, an app's own `IClock`, an answer for
      the server, a capability no browser has
- [x] 3.2 The set's metafile holds no capability in the core, and fails with one back in it
- [x] 3.3 An app built against the real set: the page with the camera reaches it, the other reaches none
- [ ] 3.4 In a browser: a page of the dashboard that asks for the server's events receives them, and one that asks for nothing
      requests no capability

## 4. What it says outside the code

- [ ] 4.1 The served runtime's delta, `docs/SERVED-RUNTIME-GROWTH.md`, the ledger
- [x] 4.2 The wiki and equantic.tech searched for what the change alters
