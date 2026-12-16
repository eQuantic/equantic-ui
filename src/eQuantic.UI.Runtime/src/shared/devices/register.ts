import { getRootServiceProvider } from '../../core/service-provider';
import { WebAppStorage } from './app-storage';
import { WebBiometrics } from './biometrics';
import { WebCamera } from './camera';
import { WebLocation } from './location';
import { WebMaps } from './maps';
import { WebMotionSensor } from './motion-sensor';
import { WebNetworkStatus } from './network-status';
import { WebPasskeys } from './passkeys';
import { WebPhotoLibrary } from './photo-library';
import { WebFilePicker } from './file-picker';
import { WebFileSaver } from './file-saver';
import { WebUploads } from './uploads';
import { WebTextClipboard } from './text-clipboard';
import { WebCultureController } from './culture-controller';
import { WebAnalytics } from './analytics';
import { WebConsent } from './consent';
import { WebUiDispatcher } from './ui-dispatcher';
import { WebClock } from './clock';
import { WebFrameTicker } from './frame-ticker';
import { WebThemeController } from './theme-controller';
import { WebServerEvents } from './server-events';
import { WebFrameHost } from './frame-host';
import { WebAppLifecycle } from './app-lifecycle';

/**
 * Registers what a BROWSER can do, under the same names the C# interfaces have.
 *
 * The native shells each declare their realizations through `IPhotonCapabilities`; this is the web's
 * equivalent, and it registers by INTERFACE NAME because that is what a transpiled page asks for —
 * C# resolves `IPhotoLibrary` from a constructor, and the string is what survives the crossing.
 *
 * Lazily: a page that never picks a picture never constructs one.
 */
export function registerDeviceCapabilities(): void {
  const services = getRootServiceProvider();
  services.registerSingleton('IPhotoLibrary', () => new WebPhotoLibrary());
  // Any file, through the same input the photo library opens, answered as PickedFiles.
  services.registerSingleton('IFilePicker', () => new WebFilePicker());
  // Its other half: a file the page made, handed to the person as a download from the press (#1022).
  services.registerSingleton('IFileSaver', () => new WebFileSaver());
  // What a page does with the files it was handed: sends them to its own server, in parts it can
  // resume, under a policy the server accepts.
  services.registerSingleton('IUploads', () => new WebUploads());
  // Registered even though it reports itself unavailable: a page that takes one must RECEIVE one,
  // or it fails to construct instead of showing the fallback it already knows how to show.
  services.registerSingleton('IBiometrics', () => new WebBiometrics());
  // What a browser CAN do for a sign-in: a passkey, over Web Authentication. Registered everywhere,
  // and it reports itself unavailable outside a secure context, for the same reason as above.
  services.registerSingleton('IPasskeys', () => new WebPasskeys());
  // A place in the person's map is a shell's to open; a page here links to a map with an anchor (#916).
  services.registerSingleton('IMaps', () => new WebMaps());
  services.registerSingleton('INetworkStatus', () => new WebNetworkStatus());
  // Whether the page is in front, in view, out of view or frozen, from the document and the window (#1566).
  services.registerSingleton('IAppLifecycle', () => new WebAppLifecycle());
  services.registerSingleton('IMotionSensor', () => new WebMotionSensor());
  services.registerSingleton('ILocation', () => new WebLocation());
  services.registerSingleton('ICamera', () => new WebCamera());
  // The app's own durable key/value store. NOT ISecretStore beside it: the browser has no vault,
  // and registering a store any script on the origin can read under that name would be the
  // framework helping an app make the mistake the two types exist to prevent.
  services.registerSingleton('IAppStorage', () => new WebAppStorage());
  // Not a device, but the same contract: a component asks for the light/dark hand by interface
  // name and never learns that on this target it is one color-scheme declaration.
  services.registerSingleton('IThemeController', () => new WebThemeController());
  // The same contract for the LANGUAGE: switching culture re-renders this page and tells the
  // server through its own cookie, and the component asking never learns either half.
  services.registerSingleton('ICultureController', () => new WebCultureController());
  services.registerSingleton('ITextClipboard', () => new WebTextClipboard());
  // TIME as a capability: a carousel that advances itself asks for this the way a photo picker asks
  // for the library, and never learns that here it is one setInterval.
  services.registerSingleton('IClock', () => new WebClock());
  // The FRAME clock, over requestAnimationFrame — one loop for every subscriber, running only
  // while someone is subscribed. Most motion never needs it: a style change glides on its own.
  services.registerSingleton('IFrameTicker', () => new WebFrameTicker());
  // Analytics: registered even without an installer — a page that tracks must RESOLVE something,
  // and the realization itself goes quiet when no collector declared itself (__EQ_ANALYTICS__).
  services.registerSingleton('IAnalytics', () => new WebAnalytics());
  // Consent: the visitor's answer to non-essential tracking, in the cookie the server and the GTM
  // installer read too. Registered unconditionally — a page that asks must resolve something.
  services.registerSingleton('IConsent', () => new WebConsent());
  // The UI thread's door. On the web it reports itself already on it — JavaScript has one thread —
  // so SetState never marshals here; a page can still post work to run after the current task.
  services.registerSingleton('IUiDispatcher', () => new WebUiDispatcher());
  // What the server publishes: one stream for the whole page, opened by the first subscription, so
  // a page that subscribes to nothing never connects.
  services.registerSingleton('IServerEvents', () => new WebServerEvents());
  // The page that frames this one, over postMessage, to and from the origins the server allowed alone.
  // Registered everywhere: outside a frame it is inert, and a page that takes one still receives one.
  services.registerSingleton('IFrameHost', () => new WebFrameHost());
}
