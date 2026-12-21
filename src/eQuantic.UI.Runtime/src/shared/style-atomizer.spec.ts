import { afterEach, beforeEach, describe, it, expect } from 'vitest';
import {
  atomicClass,
  atomicDeclaration,
  atomizeEntries,
  atomizePseudo,
  atomizeScrolled,
  declarationFor,
  hashDeclaration,
  isAdaptiveGate,
  resetAtomizerForTests,
} from './style-atomizer';
import { getPhotonTheme, setPhotonTheme } from './photon-context';
import { sharedPairTheme } from './shared-pair-theme';
// The SAME fixture the C# StyleAtomizerTests pins (EQ_UPDATE_ATOMIC_FIXTURE=1): declaration →
// rewritten value → class. Replaying it here proves the two atomizers hash identically — the
// guarantee behind hydration-by-class-identity (SSR markup classes == client lowering classes).
import fixture from './style-atomizer.fixture.json';

interface FixtureEntry {
  /** The theme the entry is written under, when it is not Photon's (C# StyleAtomizerTests.SharedPairCanonical). */
  theme?: 'shared-pair';
  prop: string;
  value: string;
  rewritten: string;
  class: string;
}

describe('style atomizer: C# ↔ TS twin (fixture cross-pin)', () => {
  const photon = getPhotonTheme();
  afterEach(() => setPhotonTheme(photon));

  it('hashes every canonical declaration to the C# class name', () => {
    for (const entry of fixture as FixtureEntry[]) {
      // Through declarationFor, not string concatenation: a vendor pair is ONE declaration written
      // twice, and the C# twin hashes the same paired text.
      expect(atomicClass(declarationFor(entry.prop, entry.rewritten))).toBe(entry.class);
    }
  });

  it('names no declaration as an adaptive gate is named (#2133)', () => {
    // `height:38px` hashes to `vc191n`, and `eq-vc191n` read as a compact gate's name.
    expect(hashDeclaration('height:38px')).toBe('vc191n');
    expect(atomizeEntries({ height: '38px' }).class).toBe('eq-_vc191n');
    for (const entry of fixture as FixtureEntry[]) {
      expect(isAdaptiveGate(entry.class), entry.class).toBe(false);
    }
  });

  it('rewrites theme colors to the same var(--eq-color-*, fallback) as C#', () => {
    for (const entry of fixture as FixtureEntry[]) {
      setPhotonTheme(entry.theme === 'shared-pair' ? sharedPairTheme() : photon);
      const atomized = atomizeEntries({ [entry.prop]: entry.value });
      expect(atomized.class, `${entry.prop}: ${entry.rewritten}`).toBe(entry.class);
    }
  });

  // Mirrors C# TranslucentVariantOfATokenColor_IsNotCorruptedByPrefixRewriting.
  it('does not rewrite a token color that merely PREFIXES a longer hex literal', () => {
    // Any fixture entry that DID rewrite gives us a real token CSS string to build on.
    const rewritten = (fixture as FixtureEntry[]).find((e) => e.rewritten.startsWith('var('));
    expect(rewritten, 'the fixture must contain at least one rewritten token').toBeTruthy();
    const tokenCss = rewritten!.value;

    // A longer literal that merely STARTS with the token is a DIFFERENT color and must survive
    // untouched: rewriting the prefix strands the trailing digits outside the var() — invalid CSS
    // the browser drops, which is how a hero grid line of white-at-4% silently vanished in the
    // site dogfood. The class is the hash of `prop:rewrittenValue`, so an intact value proves it.
    const extended = `${tokenCss}0a`;
    expect(atomizeEntries({ 'background-color': extended }).class).toBe(
      atomicClass(`background-color:${extended}`),
    );

    // Same rule inside a composite value (the grid pattern's gradient layers).
    const gradient = `linear-gradient(to right, ${extended} 1px, transparent 1px)`;
    expect(atomizeEntries({ 'background-image': gradient }).class).toBe(
      atomicClass(`background-image:${gradient}`),
    );
  });

  it('sorts classes and keeps only custom properties inline', () => {
    const atomized = atomizeEntries({
      padding: '16px',
      gap: '8px',
      '--eq-x': '42px',
    });
    const classes = atomized.class.split(' ');
    expect(classes).toHaveLength(2);
    expect([...classes].sort()).toEqual(classes);
    expect(atomized.style).toBe('--eq-x: 42px');
  });

  it('atomizes a declaration it has seen under another theme by the theme in use (#2284)', () => {
    // A declaration is atomized once per theme and looked up after: the same value written under each theme in
    // turn, and then again in the other order, is the class its own theme rewrites it to every time.
    const sharedPair = sharedPairTheme();
    const entries = (fixture as FixtureEntry[]).filter((entry) => entry.theme === 'shared-pair');
    expect(entries.length, 'the fixture must hold entries written under the shared-pair theme').toBeGreaterThan(0);
    const under = (theme: typeof photon, entry: FixtureEntry) => {
      setPhotonTheme(theme);
      return atomizeEntries({ [entry.prop]: entry.value }).class;
    };
    const photonClasses = entries.map((entry) => under(photon, entry));
    for (const [i, entry] of entries.entries()) {
      expect(under(sharedPair, entry)).toBe(entry.class);
      expect(under(photon, entry)).toBe(photonClasses[i]);
    }
    expect(entries.some((entry, i) => photonClasses[i] !== entry.class), 'a theme that rewrites no entry differently proves nothing').toBe(true);
  });

  it('memoizes: the same declaration never inserts twice', () => {
    const a = atomizeEntries({ padding: '16px' }).class;
    const b = atomizeEntries({ padding: '16px' }).class;
    expect(a).toBe(b);
  });
});

// Declarations whose hash is the same 32-bit name as another declaration's (#1947), each a source an app takes from
// its data. The values are measured against the hash by the first test, before the others rely on them.
const SOURCE_ONE = 'url("https://cdn.example.com/avatars/112789.png")';
const SOURCE_TWO = 'url("https://cdn.example.com/avatars/349192.png")';
const SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME = 'url("https://cdn.example.com/u/77774366.png")';
const SOURCE_OF_A_STATES_NAME = 'url("https://cdn.example.com/f/973282135.png")';
const SOURCE_OF_A_SCROLLS_NAME = 'url("https://cdn.example.com/s/3981741686.png")';

/** The rules the registry wrote, as the CSSOM holds them: what the browser draws by, whatever the registry thinks. */
function writtenRules(): string[] {
  const sheet = (document.getElementById('eq-atomic') as HTMLStyleElement | null)?.sheet;
  return [...(sheet?.cssRules ?? [])].map((rule) => rule.cssText);
}

function ruleOf(className: string): string[] {
  return writtenRules().filter((rule) => rule.includes(`.${className}`));
}

function nodeOf(className: string): { attributes: Record<string, string> } {
  return { attributes: { class: className } };
}

describe('a class is owned by its declaration (#1947)', () => {
  beforeEach(() => {
    document.getElementById('eq-atomic')?.remove();
    resetAtomizerForTests();
  });

  it('measures the cases against the hash', () => {
    expect(hashDeclaration(`background-image:${SOURCE_ONE}`)).toBe(hashDeclaration(`background-image:${SOURCE_TWO}`));
    expect(hashDeclaration(`background-image:${SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME}`)).toBe(hashDeclaration('display:none'));
    expect(hashDeclaration(`:hover|background-image:${SOURCE_OF_A_STATES_NAME}`)).toBe(hashDeclaration('display:none'));
    expect(hashDeclaration(`scrolled|background-image:${SOURCE_OF_A_SCROLLS_NAME}`)).toBe(hashDeclaration('display:none'));
  });

  it.each([false, true])('draws two sources that share a name each by its own rule (reversed: %s)', (reversed) => {
    const [first, second] = reversed ? [SOURCE_TWO, SOURCE_ONE] : [SOURCE_ONE, SOURCE_TWO];
    const firstClass = atomizeEntries({ 'background-image': first }).class;
    const secondClass = atomizeEntries({ 'background-image': second }).class;

    expect(secondClass).not.toBe(firstClass);
    // Read back twice, as two readers would: the CSSOM the browser draws by, and the registry's own record. They agree.
    expect(ruleOf(firstClass).join()).toContain(first);
    expect(ruleOf(secondClass).join()).toContain(second);
    expect(atomicDeclaration(nodeOf(firstClass), 'background-image')).toBe(first);
    expect(atomicDeclaration(nodeOf(secondClass), 'background-image')).toBe(second);
    // A declaration keeps the name it was given.
    expect(atomizeEntries({ 'background-image': first }).class).toBe(firstClass);
    expect(writtenRules()).toHaveLength(2);
  });

  it.each([false, true])('draws a source that takes a hidden declaration\'s name by its own rule (source first: %s)', (sourceFirst) => {
    const lower = {
      hidden: () => atomizeEntries({ display: 'none' }).class,
      source: () => atomizeEntries({ 'background-image': SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME }).class,
    };
    let hidden: string;
    let source: string;
    if (sourceFirst) {
      source = lower.source();
      hidden = lower.hidden();
    } else {
      hidden = lower.hidden();
      source = lower.source();
    }

    expect(source).not.toBe(hidden);
    expect(ruleOf(hidden).join()).toContain('display: none');
    expect(ruleOf(source).join()).toContain(SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME);
    expect(atomicDeclaration(nodeOf(hidden), 'display')).toBe('none');
    expect(atomicDeclaration(nodeOf(hidden), 'background-image')).toBeUndefined();
    expect(atomicDeclaration(nodeOf(source), 'background-image')).toBe(SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME);
    expect(atomicDeclaration(nodeOf(source), 'display')).toBeUndefined();
  });

  it.each([false, true])('keeps a state and a scroll that meet a resting declaration\'s name in their own families (resting first: %s)', (restingFirst) => {
    const lower = {
      resting: () => atomizeEntries({ display: 'none' }).class,
      state: () => atomizePseudo(':hover', { 'background-image': SOURCE_OF_A_STATES_NAME }),
      scroll: () => atomizeScrolled({ 'background-image': SOURCE_OF_A_SCROLLS_NAME }),
    };
    let resting: string;
    let state: string;
    let scroll: string;
    if (restingFirst) {
      resting = lower.resting();
      state = lower.state();
      scroll = lower.scroll();
    } else {
      scroll = lower.scroll();
      state = lower.state();
      resting = lower.resting();
    }

    expect(new Set([resting, state, scroll]).size).toBe(3);
    expect(ruleOf(resting).join()).toContain('display: none');
    expect(ruleOf(state).join()).toContain(':hover');
    expect(ruleOf(state).join()).toContain(SOURCE_OF_A_STATES_NAME);
    expect(ruleOf(scroll).join()).toContain('data-eq-scrolled');
    expect(ruleOf(scroll).join()).toContain(SOURCE_OF_A_SCROLLS_NAME);
    expect(atomicDeclaration(nodeOf(resting), 'display')).toBe('none');
    expect(atomicDeclaration(nodeOf(state), 'background-image')).toBeUndefined();
  });

  it('takes the names a served sheet gave, whatever order the browser lowers the keys in', () => {
    // The server met `display:none` first, so the source took the first name after its own, the key and its probe
    // number: `\u0004` and 1, through the same hash.
    const sourceKey = `background-image:${SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME}`;
    const hiddenName = `eq-${hashDeclaration('display:none')}`;
    const sourceName = `eq-${hashDeclaration(`${sourceKey}\u00041`)}`;
    const served = document.createElement('style');
    served.id = 'eq-atomic';
    served.textContent = `.${hiddenName}{display:none}.${sourceName}{${sourceKey}}`;
    document.head.appendChild(served);
    const before = writtenRules().length;
    expect(before, 'the served sheet must have been read by the document').toBe(2);

    // The browser lowers the source FIRST, which no page's server did.
    const source = atomizeEntries({ 'background-image': SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME }).class;
    const hidden = atomizeEntries({ display: 'none' }).class;

    expect(source).toBe(sourceName);
    expect(hidden).toBe(hiddenName);
    expect(writtenRules(), 'a name the server wrote is not written again').toHaveLength(before);
    expect(atomicDeclaration(nodeOf(source), 'background-image')).toBe(SOURCE_OF_A_HIDDEN_DECLARATIONS_NAME);
    expect(atomicDeclaration(nodeOf(hidden), 'display')).toBe('none');
  });
});
