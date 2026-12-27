- **2026-12-27 · A field names what it is to be filled with**: a User Story under #190
  ([#1762](https://github.com/eQuantic/equantic-ui/issues/1762)). A field's kind implied its autofill and nothing else could be
  asked for: no name, no postal code, no saved password. `TextEntry`, `TextInput` and `FormInput` take `autofill:`, a new enum of
  the vocabulary, `None` among its values, and what a kind implies is worked out by the node, once, where the web and the
  phones each had it. The web says HTML's word for it, an iPhone is told UIKit's content type, and Android's autofill, which saw
  one empty view, sees every field of the screen that asks: it fills a name and its password at one touch and offers to save them
  when the form leaves. Where Flutter needs an `AutofillGroup` for that, the frame knows its fields. `TextAutofill` goes, in the
  experimental track. Proposed and archived through OpenSpec (`openspec/specs/text-entry`, `openspec/specs/phone-keyboard`).
