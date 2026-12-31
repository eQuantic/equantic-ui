- **2026-12-31 · What a node decides from what it holds follows a component that changes in it**: in the
  browser a component's `setState` lowers that component alone (#1455), and four nodes decide their own
  element by something deeper than its root. A scroll view, or a `Focus`, whose only button went stayed out of
  the keyboard's reach, and one that gained a button kept a stop of its own beside it; a pressable whose text
  became a button was a `button` with a `button` inside it; a `Focus` that asks for the keyboard marked no
  field that came to stand first in it; and a code surface left a stop in the text it tells a reader is not
  there. The page mended itself at the next whole render, and the server's was always right. Each of them now
  asks through `ask` (`lowered-records.ts`), which keeps the question and the answer with every component it
  was answered through: a component lowered alone answers again, and only another answer lowers the page
  whole. A suite puts every kind of node the vocabulary declares around a component that changes what it
  draws, and a kind that joins the vocabulary fails until it stands there. Drawn over the code before, 24 of
  its 265 cases differ from the page a whole render draws
  ([#3383](https://github.com/eQuantic/equantic-ui/issues/3383)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
