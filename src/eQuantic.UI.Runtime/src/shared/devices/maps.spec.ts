import { describe, expect, it } from 'vitest';
import { getRootServiceProvider } from '../../core/service-provider';
import { WebMaps } from './maps';
import { registerDeviceCapabilities } from './register';

/**
 * The browser's IMaps (#916): registered, so a page that takes one constructs, and unavailable, so it
 * shows its own link to a map instead of a button that opens nothing.
 */
describe('WebMaps', () => {
  it('is registered under the interface a transpiled page asks for', () => {
    registerDeviceCapabilities();

    expect(getRootServiceProvider().getService('IMaps')).toBeInstanceOf(WebMaps);
  });

  it('opens nothing, and says so', async () => {
    const maps = new WebMaps();

    expect(maps.isAvailable).toBe(false);
    expect(await maps.searchAsync('Lisbon')).toBe(false);
    expect(await maps.showAsync(38.7077, -9.1365, 'Shop')).toBe(false);
  });
});
