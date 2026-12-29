## 1. The vocabulary and the fields

- [x] 1.1 `Autofill`, and `TextEntry.Autofill`: what was given, or what the kind implies
- [x] 1.2 `TextInput` and `FormInput` take `autofill`, the factories mirror it, and `AdoptConfig` takes the new one
- [x] 1.3 The declared API, the enum's values, the twins, the parity fixture and the records

## 2. The web

- [x] 2.1 `autocomplete` from the node's one value, on the server and in the browser, a field of several lines included
- [x] 2.2 A browser holds it: the attribute after hydration, on a form of the dashboard

## 3. The phones

- [x] 3.1 The session tells the keyboard what the field asks for, and starts it over when that changes
- [x] 3.2 iOS: a content type for each, and nil for none
- [x] 3.3 `AutofillSession`, and Android's virtual structure over it
- [ ] 3.4 On the emulator: a service is told of the fields, fills the form and is asked to save. On the simulator: the keyboard
  opens with the field's content type, and a field that asks for nothing after one that did is offered nothing

- [x] 3.5 A line being edited is asked for with no width, which an x64 Android drew as three dots

## 4. Proof and documentation

- [x] 4.1 Each planted mistake fails a test
- [x] 4.2 The wiki's Fields and Styles in five languages, `docs/FLUTTER-PARITY.md`, `docs/PRIOR-ART.md` and the ledger
- [x] 4.3 The company site searched
