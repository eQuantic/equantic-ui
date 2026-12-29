- **2026-12-29 · The census of looks reads through midnight**: a bug under #3142
  ([#3301](https://github.com/eQuantic/equantic-ui/issues/3301)). The census says which members of a theme's slots move nothing,
  by comparing each component drawn with one member moved against the same component drawn once and kept. A date picker rings
  today's day, so a suite running at midnight read every member asked after it as one that moves the form, and failed on thirty
  lines of its baseline. A form that differs is now drawn again under the first theme before the member is said to have moved it.
