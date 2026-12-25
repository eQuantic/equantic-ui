- **2026-12-23 · One manager decides the focus of a modal layer, on the web and on Photon**: the focus into a layer, the
  control that gets it back and the place of one that left were decided twice, in the browser's `dom/focus-trap.ts` and
  in Photon's `PhotonHost.ModalFocus.cs`, and the two differed in what neither spec said: an opener that became disabled,
  a request made as the dialog closed, a focus the user had moved. The realizers now hand `FocusManager.Attach` every
  modal layer of the frame, and `TakeRequest` answers where the focus goes: into the one that opened, on the control an
  app asked for, on its first `Focus(autofocus: true)` or on its first control, and back when it closes. A layer that
  takes another's place gives the focus back where the first would. Both files are gone, and so are
  `Pressable.InitialFocus`, `Button.InitialFocus` and `data-eq-initial-focus`: `Focus` says where a layer starts, around
  a control of any kind, and `Dialog` wraps its safe action in it. In the browser `Overlay` is a module of its own that
  brings the driver, so a page that builds one preloads it. Proposed and archived through OpenSpec
  (`openspec/specs/modal-focus`, `openspec/specs/focus-traversal`),
  [#1899](https://github.com/eQuantic/equantic-ui/issues/1899).
