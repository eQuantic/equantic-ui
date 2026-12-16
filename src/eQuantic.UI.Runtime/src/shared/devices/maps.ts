/**
 * The browser's answer about the person's map: it opens none (#916).
 *
 * A Photon shell hands its system the link that system's map answers. A page in a browser has no
 * system to hand it to, only a new tab on a map's web page, which a link with an anchor already opens
 * and which no press can be required for here. So the honest answer is `unavailable`, and a page
 * written once shows its own link in a browser and opens the map on a phone, from the same code.
 */
export class WebMaps {
  get isAvailable(): boolean {
    return false;
  }

  async searchAsync(_query: string): Promise<boolean> {
    return false;
  }

  async showAsync(_latitude: number, _longitude: number, _label: string | null = null): Promise<boolean> {
    return false;
  }
}
