/**
 * FOR SPECS: Photon's theme with its Border answered by BorderStrong's Standard pair, and no More pair. A theme an
 * app can write and the shipped palette does not hold, where one role's whole value sits inside another role's
 * written colour (#1951, #2009): the twin of the C# tests' `SharedPairTheme`, which the atomizer's shared fixture
 * names `"theme":"shared-pair"`. Nothing in the runtime imports it, so no bundle carries it.
 */

import { photonTheme } from './design-system.generated';
import { ColorToken, type AppTheme } from './value-types';

export function sharedPairTheme(): AppTheme {
  const strong = photonTheme.borderStrong;
  return Object.create(photonTheme, {
    border: { value: new ColorToken(strong.light, strong.dark) },
  }) as AppTheme;
}
