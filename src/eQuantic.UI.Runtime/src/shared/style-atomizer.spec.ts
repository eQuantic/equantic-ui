import { afterEach, describe, it, expect } from 'vitest';
import {
  atomicClass,
  atomizeEntries,
  declarationFor,
  hashDeclaration,
  isAdaptiveGate,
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
