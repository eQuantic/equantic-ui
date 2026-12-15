- **2026-12-15 · On Photon, a press that goes down while another is followed ends that one with a cancel**: the host
  follows one press, and `HearDown` began by forgetting the one it was following, so its listeners heard no up and no
  cancel and stayed in the state their down left them in, a dial still dragging
  ([#2427](https://github.com/eQuantic/equantic-ui/issues/2427)). The followed press is now cancelled where it was
  last before the new one is heard, as the gesture router already ends a pointer that goes down again. Whether Photon
  should follow more than one pointer, as Flutter and the web do, stays a decision of its own. Proposed and archived
  through OpenSpec (`openspec/specs/raw-pointer`).
