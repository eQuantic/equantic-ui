# Proposal

Closes #2305, a Task under #160 (Instruments that fail, not warn).

## Why

The wiki's Icons page still tells how icons were resolved before the write-once component model: "It was
a provider interface once (`IIconProvider` in `eQuantic.UI.Core` …), and that went with the pre-write-once
component model in 0.2.0-preview.48." "A guide page says what the current release does" sends that history
to Upgrading and the Changelog, and the documentation site's cleanup of the guide pages removed the rest of
it from 26 pages in the five languages. This paragraph could not go with them alone: `WikiVocabularyTests`
excuses the word "Core" on `Icons.md` for it, and `NoAllowanceOutlivesTheMentionItExcuses` fails every pull
request's wiki guards once the mention is gone while the allowance stays.

## What Changes

- `WikiVocabularyTests` loses the allowance `("Icons.md", "Core", "history: the provider interface that
  lived there once")`.
- The wiki branch of the same name drops the paragraph from Icons in the five languages and keeps its last
  sentence, a present fact: there is no provider interface, because a provider can only answer on the
  target it was written for, and an icon has to be the same icon on three.
- Nothing a developer using the SDK writes or meets changes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: a guard's allowance and a wiki paragraph move together, and no requirement of the product moves, so
the change sets `skip_specs`.)

## Impact

- `tests/eQuantic.UI.Web.Tests/WikiVocabularyTests.cs`.
- The wiki's Icons page, in the five languages.
