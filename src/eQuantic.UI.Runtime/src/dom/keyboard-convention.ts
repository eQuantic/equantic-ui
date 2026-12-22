import type { KeyboardConventionValue } from '../shared/enums.generated';

/**
 * Which keyboard tradition this browser's user lives in (the C# `KeyboardConvention`): Apple's on a
 * Mac, an iPad or an iPhone, the standard one everywhere else. Asked of the platform the browser
 * reports — the one fact only the host has, and the one thing a model must never guess.
 */
export function keyboardConvention(): KeyboardConventionValue {
  if (typeof navigator === 'undefined') return 'standard';
  // A browser whose user agent was overridden may name its platform as an empty text, which names none.
  const platform =
    (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ||
    navigator.platform ||
    '';
  return /mac|iphone|ipad|ipod/i.test(platform) ? 'apple' : 'standard';
}
