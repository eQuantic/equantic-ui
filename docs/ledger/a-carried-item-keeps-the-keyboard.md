- **2026-12-17 · A carried item keeps the keyboard however the app builds it again**: a drop zone reports every place
  its keyboard's carry reaches, and the dashboard's week draws where the item would land before the items of the day,
  so each report built every item one place further along. On the web the element that held the keyboard was replaced
  and the focus fell to the page as soon as the carry started, so Tab after the carry began from the top of the page;
  on Photon, which knows an element by its place, the focus fell after Space and stood on another item after Escape
  ([#2123](https://github.com/eQuantic/equantic-ui/issues/2123)). The carried item is now followed after the write of
  each report and of the cancel, as a focus node's request is applied after the write that follows it (#2392), on
  Photon in the frame after each key; and Tab moves on from the item once the cancel's rebuild is written. Proposed and
  archived through OpenSpec (`openspec/specs/drop-zones`).
