import { getRootServiceProvider } from '../core/service-provider';
import { WebFrameTicker } from './devices/frame-ticker';

/** The page's frame ticker: the one the device registry made, or one made now and registered for everyone. */
export function frameTicker(): WebFrameTicker {
  const services = getRootServiceProvider();
  const registered = services.getService<WebFrameTicker>('IFrameTicker');
  if (registered) return registered;
  const made = new WebFrameTicker();
  services.registerInstance('IFrameTicker', made);
  return made;
}
