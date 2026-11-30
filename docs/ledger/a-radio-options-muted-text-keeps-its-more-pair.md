- **2026-11-29 · Main is green again: a radio option's colour is expected as the atomizer writes it**: #1999 brought
  the radio group's option builder with a test that expected the option's text colour as `TokenCss.Value` wrote it,
  and #2013, which landed right after, writes a colour with a More pair behind the contrast toggles while a theme's
  colour is still read through its variable with its Standard pair as the fallback. Each passed alone, and main's
  web job failed on every system. The realizer writes what #2013 means, so the test was stale: it now reads the rule
  from the atomizer's own map (`ThemeVarMap.Rewrite`), and fails on a realizer whose option text loses the theme's
  variable, and with it the More pair, which the Standard pair alone would have let through
  ([#2021](https://github.com/eQuantic/equantic-ui/issues/2021)).
