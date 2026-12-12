# Tasks

## 1. The change

- [x] 1.1 Remove the `Icons.md` / `Core` allowance from `WikiVocabularyTests`
- [x] 1.2 On the wiki branch of the same name, drop the `IIconProvider` paragraph from Icons in the five languages, keeping its present-tense last sentence

## 2. Proof

- [x] 2.1 The wiki guards pass with both changes. Verify: 44 of 44 with `EQ_WIKI_DIR` on the wiki branch
- [x] 2.2 Either change alone fails. Verify: the allowance kept and the paragraph gone fails `NoAllowanceOutlivesTheMentionItExcuses`; the allowance gone and the paragraph kept fails `TheWikiSpeaksTheTreesCurrentNames`

## 3. The record

- [x] 3.1 One entry under `docs/ledger/`, citing #2305
- [x] 3.2 Archive the change with `openspec archive the-icons-page-drops-the-provider-it-once-had --yes`
