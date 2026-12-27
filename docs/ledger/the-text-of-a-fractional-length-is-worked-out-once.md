- **2026-12-27 · The web works out the text of a fractional length once**: a Bug under #2901
  ([#3116](https://github.com/eQuantic/equantic-ui/issues/3116)). The runtime rounds a style's numbers as .NET writes
  them, with big integers, and did so again for the same few values at every render, which was a third of a key in a
  line of 9,900 characters of code. It keeps each text now, up to 4,096 for each count of decimals.
