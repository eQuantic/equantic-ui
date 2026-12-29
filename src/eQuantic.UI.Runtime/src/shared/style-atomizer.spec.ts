import { afterEach, beforeEach, describe, it, expect, vi } from 'vitest';
import {
  CONTROL_HOVER,
  HAND_WRITTEN_CLASSES,
  SELECTED_DECLARATIONS,
  NameProbes,
  atomicClass,
  atomicDeclaration,
  atomicRuleText,
  atomizeEntries,
  atomizePseudo,
  atomizeScrolled,
  declarationFor,
  ensureAdaptiveGate,
  hashDeclaration,
  isAdaptiveGate,
  resetAtomizerForTests,
  hashState,
} from './style-atomizer';
import { getPhotonTheme, setPhotonTheme } from './photon-context';
import { sharedPairTheme } from './shared-pair-theme';
// The SAME fixture the C# StyleAtomizerTests pins (EQ_UPDATE_ATOMIC_FIXTURE=1): declaration →
// rewritten value → class. Replaying it here proves the two atomizers hash identically — the
// guarantee behind hydration-by-class-identity (SSR markup classes == client lowering classes).
import fixture from './style-atomizer.fixture.json';
// What the C# sink writes for every family's rule and for keys that share a name, in each order (the same C# test,
// EQ_UPDATE_ATOMIC_FIXTURE=1): the twin writes the same rule text and takes the same names, probes included.
import ownership from './style-atomizer-ownership.fixture.json';

interface OwnershipEntry {
  /** The state the declaration is written under: null at rest, `scrolled` for a pinned header's own rule. */
  family: string | null;
  prop: string;
  value: string;
  class: string;
  rule?: string;
}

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
      expect(atomicClass(hashState(declarationFor(entry.prop, entry.rewritten)), 0)).toBe(entry.class);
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
      atomicClass(hashState(`background-color:${extended}`), 0),
    );

    // Same rule inside a composite value (the grid pattern's gradient layers).
    const gradient = `linear-gradient(to right, ${extended} 1px, transparent 1px)`;
    expect(atomizeEntries({ 'background-image': gradient }).class).toBe(
      atomicClass(hashState(`background-image:${gradient}`), 0),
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

  it('names many sources that share a hash apart, reading each once, and finds the served names by their content', () => {
    // The last character of each address is solved for: the one that brings it to the hash they all share.
    const start = `background-image:url("${'a'.repeat(5000)}`;
    const state = hashState(start);
    const preimage = Math.imul(hashState('z', state), 899433627) >>> 0;
    const sources: string[] = [];
    for (let i = 0; sources.length < 400; i++) {
      const last = (hashState(`${i}`, state) ^ preimage) >>> 0;
      if (last > 127 && last < 0xd800) sources.push(`${start}${i}${String.fromCharCode(last)}")`.slice('background-image:'.length));
    }
    expect(new Set(sources.map((source) => hashDeclaration(`background-image:${source}`))).size).toBe(1);
    const lower = (source: string) => atomizeEntries({ 'background-image': source }).class;
    // What reading a source again at every name it walks costs, far under what it took: 400 million characters each way.
    const within = <T>(milliseconds: number, work: () => T): T => {
      const from = performance.now();
      const result = work();
      expect(performance.now() - from).toBeLessThan(milliseconds);
      return result;
    };

    const given = within(2000, () => sources.map(lower));
    expect(new Set(given).size).toBe(sources.length);

    resetAtomizerForTests();
    document.getElementById('eq-atomic')?.remove();
    const sheet = document.createElement('style');
    sheet.id = 'eq-atomic';
    sheet.textContent = sources.map((source, i) => `.${given[i]}{background-image:${source}}`).join('');
    document.head.appendChild(sheet);
    expect(within(2000, () => [...sources].reverse().map(lower)).reverse()).toEqual(given);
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

const SOURCE_OF_A_PROBED_NAME = 'url("https://cdn.example.com/w/2058820986.png")';

/** One entry as the lowering writes it, through the family's own entry point. */
function lower(entry: OwnershipEntry): string {
  const entries = { [entry.prop]: entry.value };
  if (entry.family === null) return atomizeEntries(entries).class;
  return entry.family === 'scrolled' ? atomizeScrolled(entries) : atomizePseudo(entry.family, entries);
}

describe('a class is owned by its declaration: the twins agree (#1947)', () => {
  const { rules, sequences, gated } = ownership as {
    rules: OwnershipEntry[];
    sequences: OwnershipEntry[][];
    gated: { css: string; entries: OwnershipEntry[] }[];
  };

  const serve = (css: string): void => {
    const element = document.createElement('style');
    element.id = 'eq-atomic';
    element.textContent = css;
    document.head.appendChild(element);
  };

  beforeEach(() => {
    document.getElementById('eq-atomic')?.remove();
    resetAtomizerForTests();
  });

  it('has cases to check', () => {
    expect(rules.length).toBeGreaterThan(0);
    expect(sequences.length).toBeGreaterThan(0);
  });

  it("writes every family's rule as C# does, and under the same name", () => {
    for (const entry of rules) {
      resetAtomizerForTests();
      document.getElementById('eq-atomic')?.remove();
      const className = lower(entry);
      expect(className, `${entry.family} ${entry.prop}`).toBe(entry.class);
      expect(atomicRuleText(className, entry.family, declarationFor(entry.prop, entry.value))).toBe(entry.rule);
    }
  });

  it('names keys that share a hash as C# does, in every order', () => {
    for (const [index, sequence] of sequences.entries()) {
      resetAtomizerForTests();
      document.getElementById('eq-atomic')?.remove();
      for (const entry of sequence) expect(lower(entry), `sequence ${index}: ${entry.family} ${entry.prop}`).toBe(entry.class);
    }
  });

  it('writes a rule for each of those keys, under the name its element carries', () => {
    const sequence = sequences.find((candidate) => candidate.some((entry) => entry.value === SOURCE_OF_A_PROBED_NAME))!;
    for (const entry of sequence) lower(entry);
    for (const entry of sequence) {
      const written = ruleOf(entry.class).join();
      expect(written, entry.class).toContain(entry.value.replace(/^url\("(.*)"\)$/, '$1'));
    }
  });

  it("takes the names a served sheet gave, every family's, with the escapes the server writes", () => {
    // The server's style element: every `</` written `\3c /`, which a rule's source can hold.
    const text = rules.map((entry) => entry.rule!).join('').split('</').join('\\3c /');
    const served = document.createElement('style');
    served.id = 'eq-atomic';
    served.textContent = text;
    document.head.appendChild(served);
    const before = writtenRules().length;
    for (const entry of rules) expect(lower(entry), `${entry.family} ${entry.prop}`).toBe(entry.class);
    expect(writtenRules(), 'every rule was the server\'s, so none was written again').toHaveLength(before);
  });

  it.each([0, 1])('takes the served names of a chain of three keys, lowered in the other order (served in order %i)', (which) => {
    const [forward, reverse] = [sequences.find((s) => s.length === 3 && s[0].value === 'none')!, sequences.find((s) => s.length === 3 && s[2].value === 'none')!];
    const served = which === 0 ? forward : reverse;
    const lowered = which === 0 ? reverse : forward;
    const text = served.map((entry) => `.${entry.class}{${declarationFor(entry.prop, entry.value)}}`).join('');
    const element = document.createElement('style');
    element.id = 'eq-atomic';
    element.textContent = text;
    document.head.appendChild(element);
    const before = writtenRules().length;
    const names = new Map(served.map((entry) => [`${entry.prop}:${entry.value}`, entry.class]));
    for (const entry of lowered) expect(lower(entry)).toBe(names.get(`${entry.prop}:${entry.value}`));
    expect(writtenRules()).toHaveLength(before);
  });

  // A sheet with adaptive gates, as the C# sink writes it: a gate's first rule reads as a plain `display` rule.
  it('has a sheet whose gates say what a declaration says', () => {
    expect(gated).toHaveLength(2);
    for (const { css } of gated) {
      expect(css).toContain('.eq-vc600{display:contents}');
      expect(css).toContain('.eq-vx840{display:none}');
    }
  });

  it.each([0, 1])("never hands a declaration the class of a served gate (sheet %i)", (which) => {
    const { css, entries } = gated[which];
    serve(css);
    for (const entry of entries) expect(lower(entry), `${entry.prop}:${entry.value}`).toBe(entry.class);
    for (const value of ['none', 'contents']) {
      const className = atomizeEntries({ display: value }).class;
      expect(isAdaptiveGate(className), `display:${value} is ${className}`).toBe(false);
      expect(ruleOf(className).join()).toContain(`display: ${value}`);
    }
  });

  it.each(['eq-vm600', 'eq-vx1200'])('writes the rules of %s, a gate the served sheet only spells', (gate) => {
    // One is the start of the served `eq-vm600-840`, and the other is a word of a served source's address.
    serve(gated[0].css);
    expect(gated[0].css).toContain(`.${gate}`);
    const written = () => writtenRules().filter((rule) => new RegExp(`\\.${gate}\\s*\\{`).test(rule));
    expect(written()).toHaveLength(0);

    ensureAdaptiveGate(gate);

    expect(written()).toHaveLength(2);
  });

  it('does not write a served gate again', () => {
    serve(gated[0].css);
    const before = writtenRules().length;
    for (const gate of ['eq-vc600', 'eq-vm600-840', 'eq-vx840']) ensureAdaptiveGate(gate);
    expect(writtenRules()).toHaveLength(before);
  });
});

/** An image source whose declaration, under `family`, hashes to the name `word` spells: its last character is solved for. */
function sourceNamed(word: string, family = ''): string {
  const inverseOfThePrime = 899433627;
  let state = parseInt(word, 36);
  for (const ch of ')"') state = Math.imul(state, inverseOfThePrime) ^ ch.charCodeAt(0);
  const before = Math.imul(state, inverseOfThePrime) >>> 0;
  const start = 'url("https://cdn.example.com/';
  for (let i = 0; ; i++) {
    const last = (hashState(`${family}background-image:${start}${i}`) ^ before) >>> 0;
    if (last > 127 && last < 0xd800) return `${start}${i}${String.fromCharCode(last)}")`;
  }
}

describe('a class written by hand is never a hash\'s (#1947)', () => {
  beforeEach(() => {
    document.getElementById('eq-atomic')?.remove();
    resetAtomizerForTests();
  });

  it.each(HAND_WRITTEN_CLASSES)('never names a declaration %s', (written) => {
    const source = sourceNamed(written.slice('eq-'.length));
    expect(atomicClass(hashState(`background-image:${source}`), 0), 'the name the hash offers').toBe(written);

    const className = atomizeEntries({ 'background-image': source }).class;

    expect(className).toBe(atomicClass(hashState(`background-image:${source}`), 1));
    expect(ruleOf(written)).toHaveLength(0);
    expect(ruleOf(className).join()).toContain(source);
  });

  it.each(SELECTED_DECLARATIONS)('names %s as the stylesheet selects it, whatever is named first (#2912)', (declaration) => {
    const name = atomicClass(hashState(declaration), 0);
    const source = sourceNamed(name.slice('eq-'.length));
    expect(atomicClass(hashState(`background-image:${source}`), 0), 'the name the hash offers').toBe(name);

    const other = atomizeEntries({ 'background-image': source }).class;
    const colon = declaration.indexOf(':');
    const own = atomizeEntries({ [declaration.slice(0, colon)]: declaration.slice(colon + 1) }).class;

    expect(own).toBe(name);
    expect(other).toBe(atomicClass(hashState(`background-image:${source}`), 1));
    expect(ruleOf(name).join()).not.toContain(source);
  });

  it('reads whose a served name is where the name starts another class of its selector', () => {
    // A control's state names `eq-pressable` beside the class, and `eq-pr` is how that starts.
    const source = sourceNamed('pr', `${CONTROL_HOVER}|`);
    const rule = atomicRuleText('eq-pr', CONTROL_HOVER, `background-image:${source}`);
    const served = document.createElement('style');
    served.id = 'eq-atomic';
    served.textContent = rule;
    document.head.appendChild(served);

    expect(atomizePseudo(CONTROL_HOVER, { 'background-image': source })).toBe('eq-pr');
    expect(writtenRules()).toHaveLength(1);
  });
});

describe('the walk of a hash goes on from where the last key stopped (#1947)', () => {
  it('offers each name once, whatever number of keys share the hash, and passes the names already held', () => {
    let offered = 0;
    const propose = (state: number, probe: number) => {
      offered++;
      return atomicClass(state, probe);
    };
    const state = hashState('display:none');
    // Names another key holds before the first walk, as a served sheet's are: the first two and one further on.
    const held = [0, 1, 40].map((probe) => atomicClass(state, probe));
    const taken = new Set(held);
    const probes = new NameProbes();

    const given = Array.from({ length: 10_000 }, () => probes.take(state, propose, taken));

    expect(offered).toBe(10_000 + held.length);
    // The names a walk from probe 0 would find, in its order.
    const expected = Array.from({ length: 10_003 }, (_, probe) => atomicClass(state, probe)).filter((name) => !held.includes(name));
    expect(given).toEqual(expected);
  });

  it('is the walk the atomic registry takes, one for each new declaration', () => {
    document.getElementById('eq-atomic')?.remove();
    resetAtomizerForTests();
    const take = vi.spyOn(NameProbes.prototype, 'take');
    try {
      const given = [SOURCE_ONE, SOURCE_TWO, SOURCE_ONE].map((source) => atomizeEntries({ 'background-image': source }).class);
      expect(take.mock.results.map((result) => result.value)).toEqual(given.slice(0, 2));
      expect(new Set(take.mock.calls.map(([state]) => state)).size, 'one hash').toBe(1);
      expect(new Set(take.mock.contexts).size, 'one walk for the sheet').toBe(1);
    } finally {
      take.mockRestore();
    }
  });
});
