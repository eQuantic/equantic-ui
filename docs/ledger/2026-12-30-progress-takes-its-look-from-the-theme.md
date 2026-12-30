- **2026-12-30 · A progress bar, a pull to refresh and a skeleton take their track, their stop and their motion from
  the theme.** `ProgressTheme` holds each part's look as a part look, where it held nine numbers and colours, and a bar
  has five sizes where it had two heights. A theme chooses whether the track runs under the indicator or over what
  remains, with a gap and a stop, and states the sweep's and the shimmer's duration and curve; Reduce Motion still
  stops both. Under `PhotonTheme` nothing that existed draws differently; under `MaterialTheme` the bar is Material 3's
  linear indicator ([#2999](https://github.com/eQuantic/equantic-ui/issues/2999)).
