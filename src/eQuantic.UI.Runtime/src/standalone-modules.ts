/**
 * The hand-written modules that are an entry of the runtime's set of their own (#2196): a page that reaches one imports
 * it from its entry, and no other page downloads it. The regex translator is the first (#1131): about 10 KB gzip that the
 * core would make every page pay, and that only a page matching a pattern needs.
 *
 * Each entry is named after its module's file (a domain of the semantics after its folder too, `semantics.text`) and re-exports the module whole, so a module here exports only what a page
 * names, under names no other module of the set uses. Nothing the core reaches may import one, or it would be in the core
 * after all: `ServedRuntimeCoreTests` reads the core's inputs and fails on it. The test that writes the twins copies this
 * list into `shared/components/modules.generated.json`, which `eqc runtime-set` builds the entries from.
 */
export const STANDALONE_MODULES = [
  'utils/regex',
  'shared/upload',
  // What a culture's calendar counts for a day, which only a drawn calendar asks. It hands over days, so in the core it brought
  // every date type, their formatter and their readers to every page (#3047).
  'shared/culture-calendar',
  // The .NET semantics by domain (#3046): each re-exports what a page's module names of it, so a page downloads the
  // domains its own code uses. The names the core already runs on are `semantics/core`, which the public entry exports.
  'semantics/async',
  'semantics/collections',
  'semantics/convert',
  'semantics/decimal',
  'semantics/format',
  'semantics/language',
  'semantics/linq',
  'semantics/math',
  'semantics/styles',
  'semantics/text',
  'semantics/time',
] as const;

/**
 * What a browser can do (#2340): the C# interface a page asks for, the module that answers it here and the class in it.
 * Each is an entry of the set like the ones above, named after its class, so a page downloads the capabilities it asks for
 * and no other. eqc writes the class into every place that resolves the interface
 * (`provide('ICamera', () => new WebCamera(), 'singleton')`), and the page's module imports it.
 *
 * A capability the browser does not have is here when a page can still use its answer: `IBiometrics` and `IMaps` report
 * themselves unavailable, so a page that requires one is built and shows the fallback it already has. `ISecretStore` is
 * left out on purpose, since the browser has no vault: a store any script of the origin can read, handed out under that
 * name, would be the framework helping an app make the mistake the two types exist to prevent.
 */
export const CAPABILITIES = {
  IAnalytics: ['shared/devices/analytics', 'WebAnalytics'],
  IAppLifecycle: ['shared/devices/app-lifecycle', 'WebAppLifecycle'],
  IAppStorage: ['shared/devices/app-storage', 'WebAppStorage'],
  IBiometrics: ['shared/devices/biometrics', 'WebBiometrics'],
  ICamera: ['shared/devices/camera', 'WebCamera'],
  IClock: ['shared/devices/clock', 'WebClock'],
  ICodeServer: ['shared/devices/code-server', 'WebCodeServer'],
  IConsent: ['shared/devices/consent', 'WebConsent'],
  ICultureController: ['shared/devices/culture-controller', 'WebCultureController'],
  IFilePicker: ['shared/devices/file-picker', 'WebFilePicker'],
  IFileSaver: ['shared/devices/file-saver', 'WebFileSaver'],
  IFrameHost: ['shared/devices/frame-host', 'WebFrameHost'],
  IFrameTicker: ['shared/devices/frame-ticker', 'WebFrameTicker'],
  ILocation: ['shared/devices/location', 'WebLocation'],
  IMaps: ['shared/devices/maps', 'WebMaps'],
  IMotionSensor: ['shared/devices/motion-sensor', 'WebMotionSensor'],
  INetworkStatus: ['shared/devices/network-status', 'WebNetworkStatus'],
  IPasskeys: ['shared/devices/passkeys', 'WebPasskeys'],
  IPhotoLibrary: ['shared/devices/photo-library', 'WebPhotoLibrary'],
  IServerEvents: ['shared/devices/server-events', 'WebServerEvents'],
  ITextClipboard: ['shared/devices/text-clipboard', 'WebTextClipboard'],
  IThemeController: ['shared/devices/theme-controller', 'WebThemeController'],
  IUiDispatcher: ['shared/devices/ui-dispatcher', 'WebUiDispatcher'],
  IUploads: ['shared/devices/uploads', 'WebUploads'],
} as const;
