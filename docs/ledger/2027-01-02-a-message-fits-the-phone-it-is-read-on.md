- **2027-01-02 · A message fits the phone it is read on**: on a screen of 390 px an email was a page of 624, because the sheet's `max-width: 100%`
  was measured against a cell that grew with the sheet, and an address of 60 characters pushed it out as well. The table around the sheet is
  laid out by its width now, a long word breaks, and Outlook on Windows keeps the 600 it is told. A box keeps the size and the ink it states,
  which closes seven lines of #2556's email baseline, a message takes a `title` and the sheet's `padding`, draws the picture it carries
  (`cid:`), and its plain text says an address once. Measured in Chrome at 320, 390 and 1280 px by `MessageInTheBrowserTests`: 296, 366 and 600.
  No real mail client was sent one ([#3442](https://github.com/eQuantic/equantic-ui/issues/3442)). Proposed and archived through OpenSpec
  (`openspec/specs/email-realizer`).
