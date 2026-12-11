# Proposal

Closes #2229, a Bug under #2069.

## Why

Since #2199 bundled the runtime with `--minify-identifiers --keep-names`, `boot` is declared under a short name and
exported as `boot` (`sPe as boot`). Two CI checks still looked for `function boot`. Both are `build-packages`'
"The Server package ships the runtime it serves" and the template gate's check of the published app's runtime. So
`build-packages` failed on every run of main from 17f6821ec on, with no message. It does not run on a pull request's
own run, which is how #2199 went green.

## What Changes

- Both checks look for `boot` as the bundle exports it: `function boot(`, `{boot,` or `,boot}`, or `x as boot`. That holds
  whether or not the minifier renames the function.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: a CI check reads the bundle the way it is now written, and no requirement of the product or the workflow moves,
so the change sets `skip_specs`.)

## Impact

- `.github/workflows/ci.yml`, two lines.
