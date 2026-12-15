- **2026-12-14 · The CSP e2e loads the first page in every culture the app serves.** #2346 reported six inline-style
  refusals on the dashboard's first load in pt-BR, which reproduced neither on main nor on the branch they were seen on,
  and the guard that should have settled it loaded the default culture only. `content-security.spec.ts` now reads the
  cultures from the dashboard's own switcher (en, pt-BR, es, ar), loads `/` in each through the cookie the switcher
  writes and through the URL's `?culture=`, checks the culture each was served in, counts what the switch itself raises
  against the culture it switched to, and fails on any violation. With `style-src-attr` dropped from the policy it fails
  in all four cultures by both carriers, six refused styles a page, the six of the report
  ([#2356](https://github.com/eQuantic/equantic-ui/issues/2356)).
