/**
 * The hand-written modules that are an entry of the runtime's set of their own (#2196): a page that reaches one imports
 * it from its entry, and no other page downloads it. The regex translator is the first (#1131): about 10 KB gzip that the
 * core would make every page pay, and that only a page matching a pattern needs.
 *
 * Each entry is named after its module's file and re-exports the module whole, so a module here exports only what a page
 * names, under names no other module of the set uses. Nothing the core reaches may import one, or it would be in the core
 * after all: `ServedRuntimeCoreTests` reads the core's inputs and fails on it. The test that writes the twins copies this
 * list into `shared/components/modules.generated.json`, which `eqc runtime-set` builds the entries from.
 */
export const STANDALONE_MODULES = ['utils/regex'] as const;
