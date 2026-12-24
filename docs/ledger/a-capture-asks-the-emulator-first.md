- **2026-12-22 · A README picture is taken once the emulator says it is staged**: `scripts/capture-readme.sh android`
  allowed the status bar's demo mode and commanded it on the next line, and the bar drops what comes before it notices
  the setting. With the clock's command lost and a later one taken, it was in demo mode and showed the real time. The
  script now asks the bar whether it allows the demo mode before it commands it, waits for the splash screen to go,
  since its icon passed for a drawn screen, and hides the notifications' icons with a flag, since Android 16 ignores
  the demo mode's way ([#2654](https://github.com/eQuantic/equantic-ui/issues/2654)). What never comes fails the
  target by name. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
