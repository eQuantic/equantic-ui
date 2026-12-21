# Proposal

Closes #2539, a Task under #160 (Instruments that fail, not warn).

## Why

The company's site, equantic.tech, is built from the private repository `eQuantic/equantic-web`, checked out beside this one at `../equantic-web`. It says what eQuantic.UI is, and it is itself an app built on a release of it, pinned in its `global.json` and its `Directory.Build.props` (0.3.0-preview.1 on its main at `d013e15`). Several places on that site describe the framework or show code written against it, each in five languages:

- the `/ui` page;
- the framework's line in the menu, the products page and the search;
- the frontend section of the install page;
- the tutorials;
- the code samples;
- the Auth product's hosted screens.

The code those pages show is text that nothing compiles. On `/code-samples`, the counter builds its tree with `new Pressable(new Text(…), …)`, where an app writes factories. On the Auth product's page, the install snippet holds an app's `AddUI(...)` call in a string.

No release of this repository moves that site, and nothing here fails when a sentence there stops being true. The working agreement names the wiki and ui.equantic.tech, and is silent about equantic.tech. The site already guards one line on its own side: `UiCopyTests` lists the keys that describe the framework and holds them to carrying no number, after its `/ui` page claimed a library of 22 components, a template name the SDK never shipped and ".NET 8". That guard keeps counts and versions out. It cannot see a sentence that the framework's next change makes false.

## What Changes

The Workflow's "Documentation and the ledger", the same text in `CLAUDE.md` and `AGENTS.md`, says:

- what the company site is, where its repository sits, and which of its pages describe the framework or show its code;
- a pull request that changes what the framework does, or what an app writes to use it, searches that site's `src/` on its `origin/main` for what it changes. Its body names either the site's pull request that corrects it, opened beside this one, or says that the site says nothing it changes;
- a sentence the change makes false is corrected at once. What the site can show only once the change is on nuget.org waits for the site's bump to that release: an example of a new API, or a capability to announce;
- the site's bump to a release goes in a pull request of the site's own, with `global.json` and `Directory.Build.props` moved together.

Other places name the step:

- Version Management names the site's bump after a release;
- the pull request template carries a checklist item for the search;
- `openspec/config.yaml`'s tasks rule names the site beside the wiki and the ledger.

The site's current drift, the counter built with `new` among it, is fixed on the site, not in this change.

For a developer who uses the SDK, nothing changes in what they write or ship. The company's site stops contradicting the framework it sells.

No part of the SDK is reached: no project, no public surface, no developer surface.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `working-agreement`: a change to the framework reads what the company site says of it and corrects it there, and both copies of the Workflow say so.
