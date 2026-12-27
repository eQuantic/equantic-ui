/**
 * .NET-compat `System.Text.RegularExpressions` (#1131): `Regex`, `Match`, `Group`, `MatchCollection` and
 * `GroupCollection`, answering what .NET answers on the other target.
 *
 * The browser's engine runs the pattern, but never the pattern as written: JavaScript reads `\w`, `\d`, `\s` and
 * `\b` as ASCII, ends a line at `\r` too, has no `\A`, `\z` or `\Z`, numbers a named group in its place, keeps no
 * capture across the iterations of a loop, and folds case by other rules (measured in #1131). So the pattern is
 * parsed here with .NET's grammar, its errors .NET's, at .NET's offsets, and written again as a `RegExp` that
 * matches the same:
 *
 * - WITHOUT the `u` flag, so the browser walks UTF-16 code units, as .NET does: `.` takes half of an emoji there too.
 * - Every class is a set of code-unit ranges and written out whole: `\w` is .NET's `[\p{L}\p{Mn}\p{Nd}\p{Pc}]`,
 *   `\s` its `[\f\n\r\t\v\x85\p{Z}]`, a negated class its complement, a subtraction its difference. The categories
 *   are the platform's, read through its property escapes, as `char.GetUnicodeCategory` already reads them
 *   (`unicode-category.ts`): equal to .NET 10's over the BMP but for the characters a later Unicode added.
 * - `IgnoreCase` is not JavaScript's `i`: each letter and each `[…]` takes in the characters .NET's case folding
 *   makes equal to its own, those whose simple lower case is the same, with the Turkish and the other cultures'
 *   dotted and dotless `i` as `RegexCaseBehavior` has them. Measured equal to .NET's over the BMP in the invariant
 *   culture, en-US and tr-TR. So an inline `(?i)` scopes as .NET's does.
 * - The anchors look at `\n` alone: `^` and `$` are lookarounds, `\A`, `\z` and `\Z` too.
 * - .NET's group numbers, the unnamed before the named, are mapped to the `RegExp`'s, through which a match's
 *   groups, a backreference and a replacement read. An atomic group is a lookahead, or in a lookbehind a lookbehind,
 *   captured and read back.
 *
 * The module is an entry of the runtime's set of its own (`standalone-modules.ts`, #2196): a page that uses a regex
 * imports `Regex` from it, and no other page downloads it. The statics are the class's own, and the classes a page never
 * names as .NET does carry a `Regex` prefix, since the set's names are one namespace and `Group` is the vocabulary's.
 *
 * What the browser cannot match as .NET does is refused when the pattern is built, with a `NotSupportedException`
 * naming the construct, never matched differently: `RightToLeft`, `\G`, a conditional, a balancing group, a group
 * name or number used twice, a backreference under `IgnoreCase` or to a group that may not have matched where it
 * is read, and a capture in a loop that may leave it unset (JavaScript forgets it, .NET keeps the last one).
 * `NonBacktracking` is refused what .NET refuses it, a lookaround, an atomic group or a backreference, in .NET's words.
 */
import { activeCulture } from './culture';
import { exception } from './exceptions';

// ---- options -------------------------------------------------------------------------------------------------

const IGNORE_CASE = 1;
const MULTILINE = 2;
const EXPLICIT_CAPTURE = 4;
const SINGLELINE = 16;
const IGNORE_WHITESPACE = 32;
const RIGHT_TO_LEFT = 64;
const ECMASCRIPT = 256;
const CULTURE_INVARIANT = 512;
const NON_BACKTRACKING = 1024;
/** The options a pattern sets inline, `(?i)` or `(?I)`. */
const INLINE_OPTIONS: ReadonlyMap<string, number> = new Map(
  [['i', IGNORE_CASE], ['m', MULTILINE], ['n', EXPLICIT_CAPTURE], ['s', SINGLELINE], ['x', IGNORE_WHITESPACE]].flatMap(
    ([letter, bit]): [string, number][] => [[letter as string, bit as number], [(letter as string).toUpperCase(), bit as number]],
  ),
);
/** What `ECMAScript` may be combined with: `IgnoreCase`, `Multiline`, `Compiled` and `CultureInvariant`. */
const ECMASCRIPT_PARTNERS = ECMASCRIPT | IGNORE_CASE | MULTILINE | 8 | CULTURE_INVARIANT;

function outOfRange(parameter: string, message = 'Specified argument was out of the range of valid values.'): Error {
  return exception('System.ArgumentOutOfRangeException', `${message} (Parameter '${parameter}')`);
}

function argumentNull(parameter: string): Error {
  return exception('System.ArgumentNullException', `Value cannot be null. (Parameter '${parameter}')`);
}

function notSupported(construct: string): Error {
  return exception('System.NotSupportedException', `${construct} does not cross to the browser: its engine cannot match it as .NET does.`);
}

/** .NET's own check of the options a regex is built with (`Regex.ValidateOptions`). */
function validateOptions(options: number): void {
  if (
    options >>> 11 !== 0 ||
    ((options & ECMASCRIPT) !== 0 && (options & ~ECMASCRIPT_PARTNERS) !== 0) ||
    ((options & NON_BACKTRACKING) !== 0 && (options & (ECMASCRIPT | RIGHT_TO_LEFT)) !== 0)
  ) {
    throw outOfRange('options');
  }
}

// ---- sets of code units --------------------------------------------------------------------------------------

/** A set of UTF-16 code units: sorted, disjoint, non-adjacent inclusive ranges, flat as [lo, hi, lo, hi, …]. */
type Ranges = readonly number[];

const FULL: Ranges = [0, 0xffff];
const NONE: Ranges = [];

function normalize(pairs: [number, number][]): Ranges {
  pairs.sort((a, b) => a[0] - b[0]);
  const out: number[] = [];
  for (const [lo, hi] of pairs) {
    if (out.length > 0 && lo <= out[out.length - 1] + 1) {
      if (hi > out[out.length - 1]) out[out.length - 1] = hi;
    } else {
      out.push(lo, hi);
    }
  }
  return out;
}

function pairsOf(set: Ranges): [number, number][] {
  const pairs: [number, number][] = [];
  for (let i = 0; i < set.length; i += 2) pairs.push([set[i], set[i + 1]]);
  return pairs;
}

function union(a: Ranges, b: Ranges): Ranges {
  return normalize([...pairsOf(a), ...pairsOf(b)]);
}

function complement(set: Ranges): Ranges {
  const out: number[] = [];
  let next = 0;
  for (let i = 0; i < set.length; i += 2) {
    if (set[i] > next) out.push(next, set[i] - 1);
    next = set[i + 1] + 1;
  }
  if (next <= 0xffff) out.push(next, 0xffff);
  return out;
}

function intersect(a: Ranges, b: Ranges): Ranges {
  return complement(union(complement(a), complement(b)));
}

function contains(set: Ranges, unit: number): boolean {
  let lo = 0;
  let hi = set.length / 2 - 1;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1;
    if (unit < set[mid * 2]) hi = mid - 1;
    else if (unit > set[mid * 2 + 1]) lo = mid + 1;
    else return true;
  }
  return false;
}

function single(unit: number): Ranges {
  return [unit, unit];
}

// ---- the classes .NET names ------------------------------------------------------------------------------------

/** .NET's general categories, as `\p{…}` names them: the two-letter ones and their one-letter groups. */
const CATEGORIES = new Set([
  'L', 'Lu', 'Ll', 'Lt', 'Lm', 'Lo', 'M', 'Mn', 'Mc', 'Me', 'N', 'Nd', 'Nl', 'No', 'P', 'Pc', 'Pd', 'Ps', 'Pe',
  'Pi', 'Pf', 'Po', 'S', 'Sm', 'Sc', 'Sk', 'So', 'Z', 'Zs', 'Zl', 'Zp', 'C', 'Cc', 'Cf', 'Cs', 'Co', 'Cn',
]);

let bmp: string | null = null;
const categories = new Map<string, Ranges>();

/**
 * The code units of a category, read once through the platform's property escape over every unit of the BMP but
 * the surrogates (which form pairs in a string and are category `Cs`, or, unpaired, `C`'s): one pass of a `u`
 * regex, which only this reading uses.
 */
function category(name: string): Ranges {
  const known = categories.get(name);
  if (known !== undefined) return known;
  const surrogates = name === 'Cs' || name === 'C';
  let set: Ranges = NONE;
  if (name !== 'Cs') {
    // A position past the surrogates stands for the unit 0x800 further on.
    const unitAt = (position: number): number => (position < 0xd800 ? position : position + 0x800);
    bmp ??= Array.from({ length: 0xf800 }, (_, position) => String.fromCharCode(unitAt(position))).join('');
    const pairs: [number, number][] = [];
    for (const run of bmp.matchAll(new RegExp(`\\p{${name}}+`, 'gu'))) {
      const first = run.index;
      const last = first + run[0].length - 1;
      if (first < 0xd800 && last >= 0xd800) {
        pairs.push([unitAt(first), 0xd7ff], [0xe000, unitAt(last)]);
      } else {
        pairs.push([unitAt(first), unitAt(last)]);
      }
    }
    set = normalize(pairs);
  }
  if (surrogates) set = union(set, [0xd800, 0xdfff]);
  categories.set(name, set);
  return set;
}

let word: Ranges | null = null;
let boundaryWord: Ranges | null = null;
let space: Ranges | null = null;

/** .NET's `\w`: `[\p{L}\p{Mn}\p{Nd}\p{Pc}]`. */
function wordClass(): Ranges {
  word ??= [category('L'), category('Mn'), category('Nd'), category('Pc')].reduce(union);
  return word;
}

/** What `\b` reads as a word's character: `\w`, the zero-width joiner and non-joiner too (`IsBoundaryWordChar`). */
function boundaryWordClass(): Ranges {
  boundaryWord ??= union(wordClass(), [0x200c, 0x200d]);
  return boundaryWord;
}

/** .NET's `\s`: `[\f\n\r\t\v\x85\p{Z}]`. */
function spaceClass(): Ranges {
  space ??= union(normalize([[0x09, 0x0d], [0x85, 0x85]]), category('Z'));
  return space;
}

/** .NET's `ECMAWordClass`: ASCII's word characters, and the dotted capital I, which .NET adds to them. */
const ECMA_WORD: Ranges = normalize([[0x30, 0x39], [0x41, 0x5a], [0x5f, 0x5f], [0x61, 0x7a], [0x130, 0x130]]);
const ECMA_DIGIT: Ranges = [0x30, 0x39];
const ECMA_SPACE: Ranges = normalize([[0x09, 0x0d], [0x20, 0x20]]);

// ---- case ----------------------------------------------------------------------------------------------------

/** How a culture folds the `i`s, as .NET's `RegexCaseBehavior` does. */
type CaseBehavior = 'invariant' | 'turkish' | 'other';

const peersByBehavior = new Map<CaseBehavior, Map<number, number[]>>();

/** The case behavior a pattern's culture gives it: the current culture's, unless `CultureInvariant` says otherwise. */
function caseBehavior(options: number): CaseBehavior {
  if ((options & CULTURE_INVARIANT) !== 0) return 'invariant';
  const name = activeCulture().format;
  if (name === '') return 'invariant';
  const language = name.split('-')[0].toLowerCase();
  return language === 'tr' || language === 'az' ? 'turkish' : 'other';
}

/**
 * Each code unit with a case peer, and its peers: the units whose simple lower case is its own. The lower case is
 * the platform's when it is one unit and the unit itself otherwise, `İ` lowered to `i` by every culture but the
 * invariant one, and `I` to the dotless `ı` by the Turkish ones.
 */
function peers(behavior: CaseBehavior): Map<number, number[]> {
  const known = peersByBehavior.get(behavior);
  if (known !== undefined) return known;
  const lower = (unit: number): number => {
    if (behavior === 'turkish' && unit === 0x49) return 0x131;
    if (behavior !== 'invariant' && unit === 0x130) return 0x69;
    const lowered = String.fromCharCode(unit).toLowerCase();
    return lowered.length === 1 ? lowered.charCodeAt(0) : unit;
  };
  const groups = new Map<number, number[]>();
  for (let unit = 0; unit <= 0xffff; unit++) {
    if (unit >= 0xd800 && unit <= 0xdfff) continue;
    const key = lower(unit);
    const group = groups.get(key);
    if (group === undefined) groups.set(key, [unit]);
    else group.push(unit);
  }
  const map = new Map<number, number[]>();
  for (const group of groups.values()) {
    if (group.length < 2) continue;
    for (const unit of group) map.set(unit, group);
  }
  peersByBehavior.set(behavior, map);
  return map;
}

/** A set with every unit's case peers taken in. */
function caseless(set: Ranges, behavior: CaseBehavior): Ranges {
  const extra: [number, number][] = [];
  for (const [unit, group] of peers(behavior)) {
    if (!contains(set, unit)) continue;
    for (const peer of group) extra.push([peer, peer]);
  }
  return extra.length === 0 ? set : union(set, normalize(extra));
}

// ---- the parsed pattern --------------------------------------------------------------------------------------

interface CaptureGroup {
  /** Where its `(` stands, and where its `)` closes it once read. */
  readonly at: number;
  closed: number;
  /** .NET's number. */
  readonly number: number;
}

type Node =
  | { readonly kind: 'set'; readonly set: Ranges }
  | { readonly kind: 'sequence'; readonly items: Node[] }
  | { readonly kind: 'alternation'; readonly branches: Node[] }
  | { readonly kind: 'group'; readonly capture: CaptureGroup | null; readonly body: Node }
  | { readonly kind: 'look'; readonly behind: boolean; readonly negate: boolean; readonly body: Node }
  | { readonly kind: 'atomic'; readonly body: Node }
  | { readonly kind: 'repeat'; readonly body: Node; readonly min: number; readonly max: number; readonly lazy: boolean }
  | { readonly kind: 'backreference'; readonly number: number; readonly caseless: boolean; readonly at: number }
  | { readonly kind: 'anchor'; readonly which: Anchor };

type Anchor =
  | 'start' | 'lineStart' | 'end' | 'lineEnd' | 'absoluteEnd' | 'endZ'
  | 'boundary' | 'nonBoundary' | 'ecmaBoundary' | 'ecmaNonBoundary';

const WORD_CHARS = /[\p{L}\p{Mn}\p{Nd}\p{Pc}\u200c\u200d]/u;

/** A character a group's name is made of, and an escape cannot name: a word character, or a joiner. */
function isWordChar(ch: string): boolean {
  return WORD_CHARS.test(ch);
}

function isDigit(ch: string | undefined): boolean {
  return ch !== undefined && ch >= '0' && ch <= '9';
}

/** The whitespace `IgnorePatternWhitespace` skips. */
function isPatternSpace(ch: string): boolean {
  return ch === ' ' || (ch >= '\t' && ch <= '\r');
}

/** What a pattern and a replacement are both read with: a place in the text, numbers, names, and .NET's error there. */
class Reader {
  protected pos = 0;

  constructor(protected readonly pattern: string) {}

  protected error(description: string): Error {
    return exception(
      'System.Text.RegularExpressions.RegexParseException',
      `Invalid pattern '${this.pattern}' at offset ${this.pos}. ${description}`,
    );
  }

  protected get rest(): number {
    return this.pattern.length - this.pos;
  }

  protected peek(): string {
    return this.pattern[this.pos];
  }

  protected decimal(): number {
    let value = 0;
    while (isDigit(this.peek())) {
      value = value * 10 + (this.pattern.charCodeAt(this.pos++) - 48);
      if (value > 0x7fffffff) throw this.tooLarge();
    }
    return value;
  }

  protected tooLarge(): Error {
    return this.error('Quantifier and capture group numbers must be less than or equal to Int32.MaxValue.');
  }

  protected name(): string {
    const start = this.pos;
    while (this.rest > 0 && isWordChar(this.peek())) this.pos++;
    return this.pattern.slice(start, this.pos);
  }
}

const NOTHING: Node = { kind: 'sequence', items: [] };

/**
 * .NET's grammar, each error its own, at the offset it reports. A pattern is read twice, as `RegexParser` reads it: the
 * first reading finds the groups, so a backreference can be checked before its group opens, and it takes every escape,
 * class and comment on its way, so one that is malformed anywhere is the error, whatever the second reading would have
 * met before it. The options scope as .NET's: an inline `(?imnsx-imnsx)` reaches the end of its group,
 * `(?imnsx-imnsx:…)` its body.
 */
class Parser extends Reader {
  private options: number;
  /** Whether this is the first reading, which knows no group yet and refuses only what is malformed by itself. */
  private scanning = true;
  /** Where each group number opens first, 0 the whole match. */
  private readonly opened = new Map<number, number>([[0, 0]]);
  private readonly names = new Map<string, number>();
  /** One past the highest group number. */
  private top = 1;
  private unnamed = 1;
  readonly captures: CaptureGroup[] = [];

  constructor(
    pattern: string,
    options: number,
    private readonly behavior: CaseBehavior,
  ) {
    super(pattern);
    this.options = options;
  }

  private get ecma(): boolean {
    return (this.options & ECMASCRIPT) !== 0;
  }

  parse(): Node {
    const options = this.options;
    this.scan();
    this.pos = 0;
    this.options = options;
    this.scanning = false;
    const node = this.alternation(false);
    if (this.rest > 0) {
      // Only a `)` stops an alternation at the top.
      this.pos++;
      throw this.error("Too many )'s.");
    }
    return node;
  }

  // ---- the first reading ----

  /** Finds the groups and numbers them: a number written keeps it, the unnamed count from 1, the names take what is left. */
  private scan(): void {
    const scopes: number[] = [];
    const named = new Map<string, number>();
    let condition = false;
    while (this.rest > 0) {
      const at = this.pos;
      const ch = this.pattern[this.pos++];
      if (ch === '\\') {
        if (this.rest > 0) this.backslash();
      } else if (ch === '#') {
        this.pos--;
        this.skipBlank();
        if (this.pos === at) this.pos++;
      } else if (ch === '[') {
        this.characterClass();
      } else if (ch === ')') {
        this.options = scopes.pop() ?? this.options;
      } else if (ch === '(') {
        if (this.pattern.startsWith('?#', this.pos)) {
          this.pos = at;
          this.skipBlank();
          condition = false;
          continue;
        }
        scopes.push(this.options);
        if (this.peek() !== '?') {
          if ((this.options & EXPLICIT_CAPTURE) === 0 && !condition) this.open(this.unnamed++, at);
        } else {
          this.pos++;
          if (this.rest > 1 && (this.peek() === '<' || this.peek() === "'")) {
            this.pos++;
            if (isDigit(this.peek())) {
              if (this.peek() !== '0') this.open(this.decimal(), at);
            } else if (isWordChar(this.peek())) {
              const name = this.name();
              if (!named.has(name)) named.set(name, at);
            }
          } else {
            this.inlineOptions();
            if (this.peek() === ')') {
              this.pos++;
              scopes.pop();
            } else if (this.peek() === '(') {
              // The parenthesis that follows is a condition's, and captures nothing.
              condition = true;
              continue;
            }
          }
        }
        condition = false;
      }
    }
    for (const [name, at] of named) {
      while (this.opened.has(this.unnamed)) this.unnamed++;
      this.names.set(name, this.unnamed);
      this.open(this.unnamed++, at);
    }
    this.unnamed = 1;
  }

  /**
   * Every group .NET gives the pattern, by number, with its name: those the first reading counted, one the second found no
   * group for among them. The first reading closes `[a-[](]]` at its first `]` and counts the `(` that follows.
   */
  groups(): Map<number, string> {
    const names = new Map([...this.names].map(([name, number]) => [number, name]));
    return new Map([...this.opened.keys()].map((number) => [number, names.get(number) ?? String(number)]));
  }

  private open(number: number, at: number): void {
    if (this.opened.has(number)) return;
    this.opened.set(number, at);
    this.top = Math.max(this.top, number + 1);
  }

  // ---- the second reading ----

  /** Branches separated by `|`, up to a `)` (which the caller takes) or the end. */
  private alternation(inGroup: boolean): Node {
    const saved = this.options;
    const branches: Node[] = [this.sequence()];
    while (this.rest > 0 && this.peek() === '|') {
      this.pos++;
      branches.push(this.sequence());
    }
    if (inGroup && this.rest === 0) throw this.error("Not enough )'s.");
    this.options = saved;
    return branches.length === 1 ? branches[0] : { kind: 'alternation', branches };
  }

  private sequence(): Node {
    const items: Node[] = [];
    for (this.skipBlank(); this.rest > 0; this.skipBlank()) {
      const ch = this.peek();
      if (ch === '|' || ch === ')') break;
      const atom = this.atom();
      if (atom === null) continue;
      items.push(this.quantified(atom));
    }
    if (items.length === 1) return items[0];
    return { kind: 'sequence', items };
  }

  /** What reads as nothing between two tokens: a `(?#…)` comment, and under `x` whitespace and a `#` comment. */
  private skipBlank(): void {
    const extended = (this.options & IGNORE_WHITESPACE) !== 0;
    while (this.rest > 0) {
      if (extended && isPatternSpace(this.peek())) {
        this.pos++;
      } else if (extended && this.peek() === '#') {
        while (this.rest > 0 && this.peek() !== '\n') this.pos++;
      } else if (this.pattern.startsWith('(?#', this.pos)) {
        const end = this.pattern.indexOf(')', this.pos);
        this.pos = end < 0 ? this.pattern.length : end + 1;
        if (end < 0) throw this.error('Unterminated (?#...) comment.');
      } else {
        break;
      }
    }
  }

  /** One atom, or null for an inline option, which reads as nothing. A quantifier here follows nothing. */
  private atom(): Node | null {
    if (this.isQuantifier()) {
      this.pos++;
      throw this.error(`Quantifier '${this.pattern[this.pos - 1]}' following nothing.`);
    }
    const ch = this.pattern[this.pos++];
    switch (ch) {
      case '(':
        return this.group();
      case '[':
        return { kind: 'set', set: this.characterClass() };
      case '\\':
        if (this.rest === 0) throw this.error('Illegal \\ at end of pattern.');
        return this.backslash();
      case '^':
        return { kind: 'anchor', which: (this.options & MULTILINE) !== 0 ? 'lineStart' : 'start' };
      case '$':
        return { kind: 'anchor', which: (this.options & MULTILINE) !== 0 ? 'lineEnd' : 'end' };
      case '.':
        return { kind: 'set', set: (this.options & SINGLELINE) !== 0 ? FULL : complement(single(0x0a)) };
      default:
        return this.literal(ch.charCodeAt(0));
    }
  }

  private literal(unit: number): Node {
    return { kind: 'set', set: this.caseless(single(unit)) };
  }

  private caseless(set: Ranges): Ranges {
    return (this.options & IGNORE_CASE) !== 0 ? caseless(set, this.behavior) : set;
  }

  /** Whether a quantifier begins here: `*`, `+`, `?`, or a `{` of `{n}`, `{n,}` or `{n,m}`; any other is a literal brace. */
  private isQuantifier(): boolean {
    const ch = this.peek();
    if (ch !== '{') return ch === '*' || ch === '+' || ch === '?';
    let at = this.pos + 1;
    if (!isDigit(this.pattern[at])) return false;
    while (isDigit(this.pattern[at])) at++;
    if (this.pattern[at] === '}') return true;
    if (this.pattern[at] !== ',') return false;
    at++;
    while (isDigit(this.pattern[at])) at++;
    return this.pattern[at] === '}';
  }

  /** The quantifier after an atom, with what reads as nothing around it; a second one is nested. */
  private quantified(atom: Node): Node {
    this.skipBlank();
    if (!this.isQuantifier()) return atom;
    const ch = this.pattern[this.pos++];
    let min = ch === '+' ? 1 : 0;
    let max = ch === '?' ? 1 : Infinity;
    if (ch === '{') {
      min = max = this.decimal();
      if (this.peek() === ',') {
        this.pos++;
        max = isDigit(this.peek()) ? this.decimal() : Infinity;
      }
      this.pos++;
    }
    this.skipBlank();
    const lazy = this.peek() === '?';
    if (lazy) this.pos++;
    if (max < min) throw this.error('Illegal {x,y} with x > y.');
    this.skipBlank();
    if (this.isQuantifier()) {
      this.pos++;
      throw this.error(`Nested quantifier '${this.pattern[this.pos - 1]}'.`);
    }
    return { kind: 'repeat', body: atom, min, max, lazy };
  }

  // ---- groups ----

  /** A group, its `(` read; null for `(?imnsx-imnsx)`, which sets the options to the end of the group around it. */
  private group(): Node | null {
    const at = this.pos - 1;
    // `(?)` opens a group, whose first token is then a quantifier that follows nothing.
    if (this.peek() !== '?' || this.pattern[this.pos + 1] === ')') {
      if ((this.options & EXPLICIT_CAPTURE) !== 0) return this.body((body) => ({ kind: 'group', capture: null, body }));
      return this.capture({ at, closed: -1, number: this.unnamed++ });
    }
    this.pos++;
    if (this.rest === 0) throw this.unrecognizedGroup();
    const ch = this.pattern[this.pos++];
    switch (ch) {
      case ':':
        return this.body((body) => ({ kind: 'group', capture: null, body }));
      case '=':
      case '!':
        return this.body((body) => ({ kind: 'look', behind: false, negate: ch === '!', body }));
      case '>':
        return this.body((body) => ({ kind: 'atomic', body }));
      case '(':
        throw notSupported('A conditional group, (?(…)…|…),');
      case '<':
      case "'": {
        const next = this.peek();
        if (next === '=' || next === '!') {
          this.pos++;
          if (ch === "'") throw this.unrecognizedGroup();
          return this.body((body) => ({ kind: 'look', behind: true, negate: next === '!', body }));
        }
        if (this.rest === 0) throw this.unrecognizedGroup();
        return this.namedGroup(ch === '<' ? '>' : "'", at);
      }
      default: {
        this.pos--;
        const saved = this.options;
        this.inlineOptions();
        if (this.rest === 0) throw this.unrecognizedGroup();
        const end = this.pattern[this.pos++];
        if (end === ')') return null;
        if (end !== ':') throw this.unrecognizedGroup();
        const node = this.body((body) => ({ kind: 'group', capture: null, body }));
        this.options = saved;
        return node;
      }
    }
  }

  private unrecognizedGroup(): Error {
    return this.error('Unrecognized grouping construct.');
  }

  /** What a group holds, and the `)` that closes it. */
  private body(node: (body: Node) => Node): Node {
    const body = this.alternation(true);
    this.pos++;
    return node(body);
  }

  private capture(capture: CaptureGroup): Node {
    this.captures.push(capture);
    const node = this.body((body) => ({ kind: 'group', capture, body }));
    capture.closed = this.pos;
    return node;
  }

  /** `(?<name>…)`, `(?<1>…)`, and the balancing `(?<name-other>…)`, checked as .NET checks it and then refused. */
  private namedGroup(close: string, at: number): Node {
    const [name, number] = this.peek() === '-' ? ['', undefined] : this.groupName(close, '-');
    if (number === 0) throw this.error('Capture number cannot be zero.');
    let balances = false;
    if ((number !== undefined || name === '') && this.rest > 1 && this.peek() === '-') {
      this.pos++;
      const [other, known] = this.groupName(close);
      if (known === undefined) throw this.undefinedGroup(other);
      balances = true;
    }
    if ((number === undefined && !balances) || this.rest === 0 || this.pattern[this.pos++] !== close) throw this.unrecognizedGroup();
    if (balances) throw notSupported('A balancing group, (?<name1-name2>…),');
    return this.capture({ at, closed: -1, number: number! });
  }

  /** A group's name and the number it stands for, undefined for a group the pattern lacks, up to `close` or `or`. */
  private groupName(close: string, or = close): [string, number | undefined] {
    const invalid = 'Invalid group name: Group names must begin with a word character.';
    const [name, number] = this.known();
    if (name === '') throw this.error(invalid);
    if (number === undefined && or === close) throw this.undefinedGroup(name);
    if (this.rest > 0 && this.peek() !== close && this.peek() !== or) throw this.error(invalid);
    return [name, number];
  }

  private undefinedGroup(name: string): Error {
    return this.error(isDigit(name[0]) ? `Reference to undefined group number ${name}.` : `Reference to undefined group name '${name}'.`);
  }

  /** The name or the number written here, '' for neither, and the number of the group it names, if the pattern has it. */
  private known(): [string, number | undefined] {
    if (isDigit(this.peek())) {
      const number = this.decimal();
      return [String(number), this.opened.has(number) ? number : undefined];
    }
    const name = this.name();
    return [name, this.names.get(name)];
  }

  /** The letters of `(?imnsx-imnsx`, in either case: each sets its option, or clears it after a `-` until a `+`. */
  private inlineOptions(): void {
    let off = false;
    for (; this.rest > 0; this.pos++) {
      const ch = this.peek();
      if (ch === '-' || ch === '+') {
        off = ch === '-';
        continue;
      }
      const bit = INLINE_OPTIONS.get(ch);
      if (bit === undefined) return;
      this.options = off ? this.options & ~bit : this.options | bit;
    }
  }

  // ---- escapes ----

  /** What a backslash writes outside a class, the backslash read and something after it. */
  private backslash(): Node {
    const ch = this.peek();
    switch (ch) {
      case 'b':
      case 'B':
        this.pos++;
        return { kind: 'anchor', which: this.ecma ? (ch === 'b' ? 'ecmaBoundary' : 'ecmaNonBoundary') : ch === 'b' ? 'boundary' : 'nonBoundary' };
      case 'A':
        this.pos++;
        return { kind: 'anchor', which: 'start' };
      case 'Z':
        this.pos++;
        return { kind: 'anchor', which: 'endZ' };
      case 'z':
        this.pos++;
        return { kind: 'anchor', which: 'absoluteEnd' };
      case 'G':
        this.pos++;
        if (this.scanning) return NOTHING;
        throw notSupported('\\G');
      case 'w':
      case 'W':
      case 's':
      case 'S':
      case 'd':
      case 'D':
      case 'p':
      case 'P':
        this.pos++;
        // The first reading leaves a property's name to the second. A class that stands alone takes in no case peer, as
        // in .NET, which folds the members of a `[…]` only: ECMAScript's `\w` never holds the Kelvin sign, nor `\W` a `k`.
        return this.scanning ? NOTHING : { kind: 'set', set: this.classEscape(ch) };
      default:
        return this.reference() ?? this.escapedLiteral();
    }
  }

  /**
   * A backreference: `\1`, `\k<name>`, `\k'name'`, or the older `\<name>`. Null, with nothing read, for what is none: a
   * number past nine no group has, which may be an octal escape, or a name nothing closes.
   */
  private reference(): Node | null {
    const start = this.pos;
    let open = this.peek();
    if (open === 'k') {
      if (this.rest > 1) {
        open = this.pattern[this.pos + 1];
        this.pos += 2;
      }
      if ((open !== '<' && open !== "'") || this.rest === 0) throw this.error('Malformed \\k<...> named back reference.');
    } else if ((open === '<' || open === "'") && this.rest > 1) {
      this.pos++;
    } else {
      return open >= '1' && open <= '9' ? this.numberedReference() : null;
    }
    const [name, number] = this.known();
    if (name !== '' && this.rest > 0 && this.pattern[this.pos++] === (open === '<' ? '>' : "'")) {
      if (this.scanning) return NOTHING;
      if (number === undefined) throw this.undefinedGroup(name);
      return this.backreference(number);
    }
    this.pos = start;
    return null;
  }

  private numberedReference(): Node | null {
    const start = this.pos;
    if (this.ecma) {
      // ECMAScript: the longest run of digits that names a group open before it.
      let number = -1;
      let value = 0;
      while (isDigit(this.peek())) {
        value = value * 10 + (this.pattern.charCodeAt(this.pos) - 48);
        if (value > this.top) break;
        if ((this.opened.get(value) ?? start) < start - 1) number = value;
        this.pos++;
      }
      if (number >= 0) return this.backreference(number);
    } else {
      const number = this.decimal();
      if (this.scanning) return NOTHING;
      if (this.opened.has(number)) return this.backreference(number);
      if (number <= 9) throw this.undefinedGroup(String(number));
    }
    this.pos = start;
    return null;
  }

  private backreference(number: number): Node {
    return { kind: 'backreference', number, caseless: (this.options & IGNORE_CASE) !== 0, at: this.pos };
  }

  private escapedLiteral(): Node {
    const unit = this.charEscape();
    return this.scanning ? NOTHING : this.literal(unit);
  }

  /** `\w \W \s \S \d \D \p{…} \P{…}`, its letter read, as a set. */
  private classEscape(ch: string): Ranges {
    switch (ch) {
      case 'w':
        return this.ecma ? ECMA_WORD : wordClass();
      case 'W':
        return complement(this.ecma ? ECMA_WORD : wordClass());
      case 's':
        return this.ecma ? ECMA_SPACE : spaceClass();
      case 'S':
        return complement(this.ecma ? ECMA_SPACE : spaceClass());
      case 'd':
        return this.ecma ? ECMA_DIGIT : category('Nd');
      case 'D':
        return complement(this.ecma ? ECMA_DIGIT : category('Nd'));
      default: {
        const set = this.property();
        return ch === 'P' ? complement(set) : set;
      }
    }
  }

  /** The `{name}` after `\p` or `\P`. */
  private property(): Ranges {
    if (this.rest < 3) throw this.error('Incomplete \\p{X} character escape.');
    if (this.pattern[this.pos++] !== '{') throw this.error('Malformed \\p{X} character escape.');
    const start = this.pos;
    while (this.rest > 0 && (isWordChar(this.peek()) || this.peek() === '-')) this.pos++;
    const name = this.pattern.slice(start, this.pos);
    if (this.rest === 0 || this.pattern[this.pos++] !== '}') throw this.error('Incomplete \\p{X} character escape.');
    if (this.scanning) return NONE;
    // Under IgnoreCase, each of the three cased categories reads as all of them, as .NET's AddCategoryFromName has it.
    if ((this.options & IGNORE_CASE) !== 0 && (name === 'Lu' || name === 'Ll' || name === 'Lt')) {
      return [category('Lu'), category('Ll'), category('Lt')].reduce(union);
    }
    if (CATEGORIES.has(name)) return category(name);
    if (name.startsWith('Is')) throw notSupported(`The Unicode block \\p{${name}}`);
    throw this.error(`Unknown property '${name}'.`);
  }

  /** The character an escape writes, the backslash at `at`, and where the escape ends: what `Unescape` reads. */
  escapeAt(at: number): [number, number] {
    this.pos = at + 1;
    const unit = this.charEscape();
    return [unit, this.pos];
  }

  /** One character written as an escape, with the backslash already read (`ScanCharEscape`). */
  private charEscape(): number {
    const ch = this.pattern[this.pos++];
    if (ch >= '0' && ch <= '7') {
      this.pos--;
      return this.octal();
    }
    switch (ch) {
      case 'x':
        return this.hex(2);
      case 'u':
        return this.hex(4);
      case 'a':
        return 0x07;
      case 'b':
        return 0x08;
      case 'e':
        return 0x1b;
      case 'f':
        return 0x0c;
      case 'n':
        return 0x0a;
      case 'r':
        return 0x0d;
      case 't':
        return 0x09;
      case 'v':
        return 0x0b;
      case 'c':
        return this.control();
    }
    if (!this.ecma && isWordChar(ch)) throw this.error(`Unrecognized escape sequence \\${ch}.`);
    return ch.charCodeAt(0);
  }

  /** Up to three octal digits, at most 0o377 as .NET reads them. */
  private octal(): number {
    let value = 0;
    let digits = 0;
    while (digits < 3 && this.rest > 0 && this.peek() >= '0' && this.peek() <= '7') {
      const next = value * 8 + (this.pattern.charCodeAt(this.pos) - 48);
      if (this.ecma && next > 0xff) break;
      value = next;
      this.pos++;
      digits++;
    }
    return value & 0xff;
  }

  private hex(count: number): number {
    let value = 0;
    let read = 0;
    if (this.rest >= count) {
      for (; read < count; read++) {
        const digit = parseInt(this.pattern[this.pos++], 16);
        if (Number.isNaN(digit)) break;
        value = value * 16 + digit;
      }
    }
    if (read < count) throw this.error('Insufficient or invalid hexadecimal digits.');
    return value;
  }

  private control(): number {
    if (this.rest === 0) throw this.error('Missing control character.');
    let ch = this.pattern.charCodeAt(this.pos++);
    if (ch >= 0x61 && ch <= 0x7a) ch -= 0x20;
    ch -= 0x40;
    if (ch >= 0 && ch < 0x20) return ch;
    throw this.error('Unrecognized control character.');
  }

  // ---- classes ----

  /**
   * A `[…]` class, its `[` read: its members, a leading `^`, ranges, and a trailing `-[…]` subtracted. A `-` makes a
   * range only after one character: after `\w` or a range it is a member, so `[\w-.]` holds a word character, `-` and `.`.
   */
  private characterClass(): Ranges {
    let negate = false;
    // A `]` that comes first is a member, except after ECMAScript's `[^`.
    let first = true;
    if (this.peek() === '^') {
      this.pos++;
      negate = true;
      first = !(this.ecma && this.peek() === ']');
    }
    const pairs: [number, number][] = [];
    let set: Ranges = NONE;
    let subtracted: Ranges = NONE;
    let low: number | null = null;
    for (; this.rest > 0; first = false) {
      let ch = this.pattern[this.pos++];
      let unit = ch.charCodeAt(0);
      let subtracts = false;
      if (ch === ']' && !first) {
        // The case is taken in before a negation, as .NET adds a class's case peers to its members: `[^a]` under
        // IgnoreCase refuses the `A` too.
        const members = this.scanning ? NONE : this.caseless(union(set, normalize(pairs)));
        return intersect(negate ? complement(members) : members, complement(subtracted));
      }
      if (ch === '\\' && this.rest > 0) {
        ch = this.peek();
        if ('wWsSdDpP'.includes(ch)) {
          this.pos++;
          if (low !== null && !this.scanning) throw this.error(`Cannot include class \\${ch} in character range.`);
          set = union(set, this.classEscape(ch));
          continue;
        }
        unit = this.charEscape();
        if (ch === '-') {
          // An escaped `-` ends a range, and never begins one.
          if (this.scanning) continue;
          if (low !== null && low > unit) throw this.error('[x-y] range in reverse order.');
          pairs.push([low ?? unit, unit]);
          low = null;
          continue;
        }
        ch = '';
      }
      if (low !== null) {
        subtracts = ch === '[' && !this.scanning;
        if (!subtracts && low > unit && !this.scanning) throw this.error('[x-y] range in reverse order.');
        pairs.push([low, subtracts ? low : unit]);
        low = null;
      } else if (this.rest > 1 && this.peek() === '-' && this.pattern[this.pos + 1] !== ']') {
        low = unit;
        this.pos++;
      } else if (ch === '-' && this.peek() === '[' && !first) {
        this.pos++;
        subtracts = true;
      } else {
        pairs.push([unit, unit]);
      }
      if (subtracts) {
        subtracted = this.characterClass();
        if (!this.scanning && this.rest > 0 && this.peek() !== ']') throw this.error('A subtraction must be the last element in a character class.');
      }
    }
    throw this.error('Unterminated [] set.');
  }
}

// ---- what the browser cannot match as .NET does --------------------------------------------------------------

/** Whether a node may match nothing: what a loop's empty turn reads, which the two engines take differently. */
function nullable(node: Node): boolean {
  switch (node.kind) {
    case 'set':
      return false;
    case 'sequence':
      return node.items.every(nullable);
    case 'alternation':
      return node.branches.some(nullable);
    case 'group':
    case 'atomic':
      return nullable(node.body);
    case 'repeat':
      return node.min === 0 || nullable(node.body);
    default:
      // A lookaround, an anchor and a backreference consume nothing, or may.
      return true;
  }
}

/** Whether a node always takes part where it stands, given its place among its parent's. */
function certainChild(parent: Node): boolean {
  switch (parent.kind) {
    case 'alternation':
      return false;
    case 'repeat':
      return parent.min > 0;
    case 'look':
      return !parent.negate;
    default:
      return true;
  }
}

interface Placed {
  readonly node: Node;
  /** The nodes above it, the outermost first. */
  readonly path: readonly Node[];
}

/** The nodes a node holds, in the order they are written. */
function below(node: Node): readonly Node[] {
  switch (node.kind) {
    case 'sequence':
      return node.items;
    case 'alternation':
      return node.branches;
    case 'group':
    case 'look':
    case 'atomic':
    case 'repeat':
      return [node.body];
    default:
      return [];
  }
}

function walk(node: Node, path: readonly Node[], visit: (placed: Placed) => void): void {
  visit({ node, path });
  const under = [...path, node];
  for (const child of below(node)) walk(child, under, visit);
}

/**
 * What .NET's `NonBacktracking` engine takes no pattern with, by the words its refusal names it with, or null for a node
 * it takes. A lookaround that holds nothing is none: .NET reads it as what always matches, or never does.
 */
function needsBacktracking(node: Node): string | null {
  switch (node.kind) {
    case 'look':
      if (node.body.kind === 'sequence' && node.body.items.length === 0) return null;
      return node.negate
        ? 'negative lookahead (?! pattern) or negative lookbehind (?<! pattern)'
        : 'positive lookahead (?= pattern) or positive lookbehind (?<= pattern)';
    case 'atomic':
      return 'atomic subexpressions (?> pattern)';
    case 'backreference':
      return 'backreference (\\ number)';
    default:
      return null;
  }
}

/**
 * .NET's own refusal of what `NonBacktracking` cannot match, in its words. The browser's engine could match it, and
 * the page would then answer where the server throws. .NET names the outermost construct, and the last among siblings.
 * It also reads a few of them away before it looks, a lookahead over an anchor alone (`(?=^)`) or a loop that never
 * needs its lookaround (`(?=a)?`), and those are refused here.
 */
function refuseBacktracking(root: Node): void {
  const waiting: Node[] = [root];
  for (let node = waiting.pop(); node !== undefined; node = waiting.pop()) {
    const construct = needsBacktracking(node);
    if (construct !== null) {
      throw exception(
        'System.NotSupportedException',
        `RegexOptions.NonBacktracking is not supported in conjunction with expressions containing: '${construct}'.`,
      );
    }
    waiting.push(...below(node));
  }
}

/**
 * The refusals the parse cannot see, read over the whole tree once the numbers are known: a backreference the
 * browser would read where .NET fails, or under `IgnoreCase`, which only JavaScript's `i` could compare; and a
 * capture in a loop that may leave it unset, which JavaScript forgets and .NET keeps.
 */
function refuseWhatDiffers(root: Node, ecma: boolean): void {
  const placed: Placed[] = [];
  walk(root, [], (item) => placed.push(item));
  const groupOf = new Map<number, Placed>();
  for (const item of placed) {
    if (item.node.kind === 'group' && item.node.capture !== null) groupOf.set(item.node.capture.number, item);
  }
  for (const item of placed) {
    const node = item.node;
    // A turn of a loop past its minimum that matches nothing: JavaScript refuses it, .NET takes it, and the
    // match and its groups part ways (ES's RepeatMatcher against .NET's empty-loop check).
    if (node.kind === 'repeat' && node.max > node.min && nullable(node.body)) {
      throw notSupported('A loop whose body may match nothing');
    }
    if (node.kind === 'group' && node.capture !== null) {
      // A capture in a loop must take part in every turn of it, or JavaScript forgets what an earlier turn took.
      for (let i = item.path.length - 1; i >= 0; i--) {
        const above = item.path[i];
        if (above.kind !== 'repeat' || above.max <= 1) continue;
        for (let j = i + 1; j < item.path.length; j++) {
          if (!certainChild(item.path[j])) throw notSupported('A group that a loop may leave unset');
        }
      }
    }
    if (node.kind !== 'backreference') continue;
    if (node.caseless) throw notSupported('A backreference under IgnoreCase');
    if (item.path.some((above) => above.kind === 'look' && above.behind)) throw notSupported('A backreference in a lookbehind');
    const group = groupOf.get(node.number);
    if (ecma) {
      // A group that did not match reads as nothing in both, but a turn of a loop forgets it in JavaScript alone, so
      // one read before it closes answers what the turn before took in .NET, and nothing in the browser.
      const loop = (above: Node): boolean => above.kind === 'repeat' && above.max > 1 && item.path.includes(above);
      if (group !== undefined && (group.node as { capture: CaptureGroup }).capture.closed > node.at && group.path.some(loop)) {
        throw notSupported('A backreference a loop reads before its group closes');
      }
      continue;
    }
    if (group === undefined) throw notSupported('A backreference to a group that may not have matched');
    const capture = (group.node as { capture: CaptureGroup }).capture;
    if (capture.closed < 0 || capture.closed > node.at) throw notSupported('A backreference to a group that may not have matched');
    // From the nearest node both stand under, down to the group, every step must take part.
    let common = 0;
    while (common < group.path.length && common < item.path.length && group.path[common] === item.path[common]) common++;
    for (let j = common; j < group.path.length; j++) {
      if (!certainChild(group.path[j])) throw notSupported('A backreference to a group that may not have matched');
    }
    if (common > 0) {
      const shared = group.path[common - 1];
      if (shared.kind === 'alternation') throw notSupported('A backreference to a group that may not have matched');
    }
  }
}

// ---- the RegExp ----------------------------------------------------------------------------------------------

function hex4(unit: number): string {
  return '\\u' + unit.toString(16).padStart(4, '0');
}

/** A set as a class of the browser's, every unit escaped, so nothing in it reads as syntax. */
function classSource(set: Ranges): string {
  if (set.length === 0) return '[]';
  if (set.length === 2 && set[0] === 0 && set[1] === 0xffff) return '[\\s\\S]';
  if (set.length === 2 && set[0] === set[1]) {
    const unit = set[0];
    const ch = String.fromCharCode(unit);
    if (/[A-Za-z0-9 _]/.test(ch)) return ch;
    return hex4(unit);
  }
  let source = '[';
  for (let i = 0; i < set.length; i += 2) {
    source += hex4(set[i]);
    if (set[i + 1] !== set[i]) source += (set[i + 1] === set[i] + 1 ? '' : '-') + hex4(set[i + 1]);
  }
  return source + ']';
}

interface Written {
  readonly source: string;
  /** For each of .NET's group numbers, the browser's. */
  readonly groups: Map<number, number>;
}

function write(root: Node): Written {
  let next = 1;
  const groups = new Map<number, number>();
  let wordSource: string | null = null;
  const words = (): string => (wordSource ??= classSource(boundaryWordClass()));
  const ecmaWords = (): string => classSource(ECMA_WORD);
  // A single unit, a class or a group needs no group around it to be repeated.
  const quantifiable = (node: Node, source: string): string =>
    node.kind === 'set' || (node.kind === 'group' && node.capture !== null) ? source : `(?:${source})`;
  // `behind`: in a lookbehind, whose terms the browser reads from the right to the left, as .NET does.
  const emit = (node: Node, behind: boolean): string => {
    switch (node.kind) {
      case 'set':
        return classSource(node.set);
      case 'sequence':
        return node.items.map((item) => emit(item, behind)).join('');
      case 'alternation':
        return `(?:${node.branches.map((branch) => emit(branch, behind)).join('|')})`;
      case 'group': {
        if (node.capture === null) return `(?:${emit(node.body, behind)})`;
        groups.set(node.capture.number, next++);
        return `(${emit(node.body, behind)})`;
      }
      case 'look':
        return `(?${node.behind ? '<' : ''}${node.negate ? '!' : '='}${emit(node.body, node.behind)})`;
      case 'atomic': {
        // What the body matched first is taken whole: a lookaround captures it, and a backreference read after it
        // consumes it, in a group of its own, so a digit written next is not read as part of its number.
        const index = next++;
        const body = `(${emit(node.body, behind)})`;
        return behind ? `(?:\\${index})(?<=${body})` : `(?=${body})(?:\\${index})`;
      }
      case 'repeat': {
        const body = quantifiable(node.body, emit(node.body, behind));
        const max = node.max === Infinity ? '' : String(node.max);
        let quantifier: string;
        if (node.min === 0 && node.max === Infinity) quantifier = '*';
        else if (node.min === 1 && node.max === Infinity) quantifier = '+';
        else if (node.min === 0 && node.max === 1) quantifier = '?';
        else if (node.min === node.max) quantifier = `{${node.min}}`;
        else quantifier = `{${node.min},${max}}`;
        return body + quantifier + (node.lazy ? '?' : '');
      }
      case 'backreference': {
        // The whole match, which ECMAScript's `\k<0>` names, is not closed while it is matched and reads as nothing.
        const index = groups.get(node.number);
        return index === undefined ? '(?:)' : `(?:\\${index})`;
      }
      case 'anchor':
        switch (node.which) {
          case 'start':
            return '(?<![\\s\\S])';
          case 'lineStart':
            return '(?<![^\\n])';
          case 'end':
          case 'endZ':
            return '(?=\\n?(?![\\s\\S]))';
          case 'lineEnd':
            return '(?![^\\n])';
          case 'absoluteEnd':
            return '(?![\\s\\S])';
          case 'boundary':
            return `(?:(?<=${words()})(?!${words()})|(?<!${words()})(?=${words()}))`;
          case 'nonBoundary':
            return `(?:(?<=${words()})(?=${words()})|(?<!${words()})(?!${words()}))`;
          // ECMAScript's word characters are .NET's ECMAWordClass, the dotted capital I among them, not JavaScript's.
          case 'ecmaBoundary':
            return `(?:(?<=${ecmaWords()})(?!${ecmaWords()})|(?<!${ecmaWords()})(?=${ecmaWords()}))`;
          case 'ecmaNonBoundary':
            return `(?:(?<=${ecmaWords()})(?=${ecmaWords()})|(?<!${ecmaWords()})(?!${ecmaWords()}))`;
        }
    }
  };
  // Two passes, so a backreference written before the group it reads (ECMAScript allows it) finds its index.
  emit(root, false);
  next = 1;
  const source = emit(root, false);
  return { source, groups };
}

// ---- the compiled pattern ------------------------------------------------------------------------------------

interface Compiled {
  readonly regexp: RegExp;
  /** .NET's group numbers, in order. */
  readonly numbers: number[];
  /** For each of them, the browser's, but for a group .NET counts and the pattern does not hold, which never matches. */
  readonly browserIndex: Map<number, number>;
  /** The names .NET gives the groups, by number. */
  readonly names: Map<number, string>;
  readonly numberByName: Map<string, number>;
}

function compile(pattern: string, options: number): Compiled {
  if ((options & RIGHT_TO_LEFT) !== 0) throw notSupported('RegexOptions.RightToLeft');
  const behavior = caseBehavior(options);
  const parser = new Parser(pattern, options, behavior);
  const root = parser.parse();
  if ((options & NON_BACKTRACKING) !== 0) refuseBacktracking(root);
  if (new Set(parser.captures.map((capture) => capture.number)).size < parser.captures.length) {
    // The browser keeps each group apart.
    throw notSupported('A group number or name two groups share');
  }
  refuseWhatDiffers(root, (options & ECMASCRIPT) !== 0);
  const written = write(root);
  const names = parser.groups();
  const numberByName = new Map([...names].map(([number, name]) => [name, number]));
  const numbers = [...names.keys()].sort((a, b) => a - b);
  const browserIndex = new Map<number, number>([[0, 0], ...written.groups]);
  // `d`: where each group matched, which a group's Index reads.
  return { regexp: new RegExp(written.source, 'gd'), numbers, browserIndex, names, numberByName };
}

// ---- matches -------------------------------------------------------------------------------------------------

/** `Capture`: where a group matched, in the whole text. */
export class RegexCapture {
  constructor(
    protected readonly text: string,
    readonly index: number,
    readonly length: number,
  ) {}

  get value(): string {
    return this.text.substr(this.index, this.length);
  }

  toString(): string {
    return this.value;
  }
}

/** `Group`: a capture that may not have matched, and its name. */
export class RegexGroup extends RegexCapture {
  constructor(
    text: string,
    index: number,
    length: number,
    readonly success: boolean,
    readonly name: string,
  ) {
    super(text, index, length);
  }
}

/** A group missing from a match, by a number or a name its regex does not have. */
const MISSING = new RegexGroup('', 0, 0, false, '');

/**
 * `GroupCollection`: a match's groups by .NET's number or by name. Walked, it counts from 0 and reads each count as a
 * NUMBER, as .NET's does: over `(?<2>a)`, whose groups are 0 and 2, the second one walked is the group 1 it lacks.
 */
export class RegexGroupCollection {
  constructor(
    private readonly all: readonly RegexGroup[],
    private readonly numbers: readonly number[],
    private readonly regex: Regex | null,
  ) {}

  get count(): number {
    return this.all.length;
  }

  item(key: number | string): RegexGroup {
    if (key == null) throw argumentNull('name');
    const at = this.numbers.indexOf(typeof key === 'number' ? key : this.numberOf(key));
    return at < 0 ? MISSING : this.all[at];
  }

  containsKey(key: string): boolean {
    if (key == null) throw argumentNull('name');
    return this.numberOf(key) >= 0;
  }

  private numberOf(name: string): number {
    return this.regex?.groupNumberFromName(name) ?? -1;
  }

  get keys(): string[] {
    return this.values.map((group) => group.name);
  }

  get values(): RegexGroup[] {
    return this.all.map((_, i) => this.item(i));
  }

  /** What `Split` puts in after a piece: a text for each group that matched, found by its place and read by number. */
  captured(): string[] {
    return this.all.flatMap((group, i) => (i > 0 && group.success ? [this.item(i).value] : []));
  }

  /** The group of the highest number, which `$+` writes. */
  last(): RegexGroup {
    return this.all[this.all.length - 1];
  }

  [Symbol.iterator](): Iterator<RegexGroup> {
    return this.values[Symbol.iterator]();
  }
}

/** `Match`: the group of the whole match, with its groups and the way to the next one. */
export class RegexMatch extends RegexGroup {
  /** `Match.Empty`: the failed match, whose one group is itself. */
  static readonly empty: RegexMatch = new RegexMatch(null, '', 0, 0, false, [], 0, 0);

  readonly groups: RegexGroupCollection;

  constructor(
    private readonly regex: Regex | null,
    text: string,
    index: number,
    length: number,
    success: boolean,
    /** The groups after the 0th, by .NET's numbers. */
    groups: readonly [number, RegexGroup][],
    /** Where the text the regex reads begins and ends: the whole text unless `Match(input, beginning, length)`. */
    private readonly beginning: number,
    private readonly end: number,
  ) {
    super(text, index, length, success, '0');
    this.groups = new RegexGroupCollection([this, ...groups.map(([, group]) => group)], [0, ...groups.map(([number]) => number)], regex);
  }

  /** The text the match was found in, which a replacement's `$_`, `` $` `` and `$'` read. */
  get input(): string {
    return this.text;
  }

  nextMatch(): RegexMatch {
    if (this.regex === null || !this.success) return RegexMatch.empty;
    return this.regex.run(this.text, this.index + this.length, this.beginning, this.end, this.length === 0);
  }

  result(replacement: string): string {
    if (replacement == null) throw argumentNull('replacement');
    if (this.regex === null || !this.success) {
      throw exception('System.NotSupportedException', 'Result cannot be called on a failed Match.');
    }
    return this.regex.substitution(replacement).apply(this);
  }
}

/** `MatchCollection`: every match, found as .NET walks the text. */
export class RegexMatchCollection {
  constructor(private readonly all: readonly RegexMatch[]) {}

  get count(): number {
    return this.all.length;
  }

  item(i: number): RegexMatch {
    if (i < 0 || i >= this.all.length) throw outOfRange('i');
    return this.all[i];
  }

  [Symbol.iterator](): Iterator<RegexMatch> {
    return this.all[Symbol.iterator]();
  }
}

// ---- replacements --------------------------------------------------------------------------------------------

/** What a replacement writes: text, a group by .NET's number, or what `` $` ``, `$'`, `$+` and `$_` name. */
type Part =
  | { readonly text: string }
  | { readonly group: number }
  | { readonly special: 'left' | 'right' | 'last' | 'whole' };

const SPECIALS: ReadonlyMap<string, Part> = new Map<string, Part>([
  ['$', { text: '$' }],
  ['&', { group: 0 }],
  ['`', { special: 'left' }],
  ["'", { special: 'right' }],
  ['+', { special: 'last' }],
  ['_', { special: 'whole' }],
]);

/** A replacement read by .NET's rules (`RegexParser.ScanReplacement`), against the groups of one regex. */
class Substitution extends Reader {
  private readonly parts: Part[] = [];

  constructor(
    replacement: string,
    private readonly regex: Regex,
    private readonly ecma: boolean,
  ) {
    super(replacement);
    let text = '';
    while (this.rest > 0) {
      const ch = this.pattern[this.pos++];
      const back = this.pos;
      const part = ch === '$' ? this.dollar() : null;
      if (part === null) {
        // Text, or a `$` that writes nothing of .NET's: what follows it is read again as text.
        this.pos = back;
        text += ch;
      } else if ('text' in part) {
        text += part.text;
      } else {
        if (text.length > 0) this.parts.push({ text });
        text = '';
        this.parts.push(part);
      }
    }
    if (text.length > 0) this.parts.push({ text });
  }

  /** What a `$` writes, the `$` read, or null for a `$` that is text. */
  private dollar(): Part | null {
    if (this.peek() === '{' && this.rest > 1) {
      this.pos++;
      const number = isDigit(this.peek()) ? this.decimal() : this.regex.groupNumberFromName(this.name());
      return this.pattern[this.pos++] === '}' && this.regex.hasGroup(number) ? { group: number } : null;
    }
    if (isDigit(this.peek())) return this.numbered();
    const special = SPECIALS.get(this.peek()) ?? null;
    if (special !== null) this.pos++;
    return special;
  }

  /** `$1`: every digit that follows, or, under ECMAScript, the longest run of them that names a group. */
  private numbered(): Part | null {
    if (!this.ecma) {
      const number = this.decimal();
      return this.regex.hasGroup(number) ? { group: number } : null;
    }
    let part: Part | null = null;
    let end = this.pos;
    let value = 0;
    while (isDigit(this.peek())) {
      value = value * 10 + (this.pattern.charCodeAt(this.pos) - 48);
      if (value > 0x7fffffff) throw this.tooLarge();
      this.pos++;
      if (!this.regex.hasGroup(value)) continue;
      part = { group: value };
      end = this.pos;
    }
    this.pos = end;
    return part;
  }

  apply(match: RegexMatch): string {
    const input = match.input;
    let out = '';
    for (const part of this.parts) {
      if ('text' in part) out += part.text;
      else if ('group' in part) out += match.groups.item(part.group).value;
      else if (part.special === 'left') out += input.slice(0, match.index);
      else if (part.special === 'right') out += input.slice(match.index + match.length);
      else if (part.special === 'last') out += match.groups.last().value;
      else out += input;
    }
    return out;
  }
}

// ---- Regex ---------------------------------------------------------------------------------------------------

/** `System.Text.RegularExpressions.Regex`. */
export class Regex {
  private readonly compiled: Compiled;
  /** The replacement read last, which is all .NET keeps: a loop reads its replacement once, and a text made anew for
   * each call is not held. */
  private replacement: { readonly text: string; readonly read: Substitution } | null = null;

  // ---- the statics: each builds its regex through the cache, as .NET's do ----

  static isMatch(input: string, pattern: string, options = 0): boolean {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).isMatch(input);
  }

  static match(input: string, pattern: string, options = 0): RegexMatch {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).match(input);
  }

  static matches(input: string, pattern: string, options = 0): RegexMatchCollection {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).matches(input);
  }

  static count(input: string, pattern: string, options = 0): number {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).count(input);
  }

  static replace(input: string, pattern: string, replacement: string, options = 0): string {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).replace(input, replacement);
  }

  /** `Regex.Replace` with a `MatchEvaluator`. */
  static replaceEach(input: string, pattern: string, evaluator: (match: RegexMatch) => string | null, options = 0): string {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).replaceEach(input, evaluator);
  }

  static split(input: string, pattern: string, options = 0): string[] {
    if (input == null) throw argumentNull('input');
    return cached(pattern, options).split(input);
  }

  /** `Match.Empty`, the failed match. */
  static emptyMatch(): RegexMatch {
    return RegexMatch.empty;
  }

  /** `Regex.Escape`: `\`, `*`, `+`, `?`, `|`, `{`, `[`, `(`, `)`, `^`, `$`, `.`, `#` and white space escaped. */
  static escape(str: string): string {
    if (str == null) throw argumentNull('str');
    let out = '';
    for (const ch of str) {
      switch (ch) {
        case '\t':
          out += '\\t';
          break;
        case '\n':
          out += '\\n';
          break;
        case '\f':
          out += '\\f';
          break;
        case '\r':
          out += '\\r';
          break;
        case ' ':
          out += '\\ ';
          break;
        default:
          out += '\\*+?|{[()^$.#'.includes(ch) ? '\\' + ch : ch;
      }
    }
    return out;
  }

  /** `Regex.Unescape`: each escape read as a pattern's, refused as .NET refuses it. */
  static unescape(str: string): string {
    if (str == null) throw argumentNull('str');
    const parser = new Parser(str, 0, 'invariant');
    let out = '';
    let pos = 0;
    while (pos < str.length) {
      if (str[pos] !== '\\') {
        out += str[pos++];
        continue;
      }
      // A backslash with nothing after it is dropped.
      if (pos === str.length - 1) break;
      const [unit, next] = parser.escapeAt(pos);
      out += String.fromCharCode(unit);
      pos = next;
    }
    return out;
  }

  constructor(
    private readonly pattern: string,
    readonly options = 0,
    /** The match timeout, which is accepted and not enforced: the browser cannot interrupt a match. */
    timeout: unknown = null,
  ) {
    void timeout;
    if (pattern == null) throw argumentNull('pattern');
    validateOptions(options);
    this.compiled = compile(pattern, options);
  }

  get rightToLeft(): boolean {
    return false;
  }

  toString(): string {
    return this.pattern;
  }

  // ---- the groups ----

  hasGroup(number: number): boolean {
    return this.compiled.names.has(number);
  }

  getGroupNames(): string[] {
    return this.compiled.numbers.map((number) => this.compiled.names.get(number)!);
  }

  getGroupNumbers(): number[] {
    return [...this.compiled.numbers];
  }

  groupNameFromNumber(number: number): string {
    return this.compiled.names.get(number) ?? '';
  }

  /** The number a name has: .NET looks it up among its names, and over groups that are all unnamed and leave no gap it
   * keeps no names and reads the text as a number, so `01` is the group 1 of `(a)` and none of `(?<x>a)(b)`. */
  groupNumberFromName(name: string): number {
    if (name == null) throw argumentNull('name');
    const { numberByName, numbers, names } = this.compiled;
    const known = numberByName.get(name);
    if (known !== undefined) return known;
    if (!/^\d+$/.test(name) || numbers.some((number, i) => number !== i || names.get(number) !== String(i))) return -1;
    return Number(name) < numbers.length ? Number(name) : -1;
  }

  // ---- matching ----

  /**
   * The match from `start` in the text from `beginning` to `end`, starting one unit further after an empty
   * match, as .NET's `NextMatch` does. The browser reads only that text, so its anchors and lookbehinds stop at
   * its edges, as .NET's do for `Match(input, beginning, length)`.
   */
  run(text: string, start: number, beginning: number, end: number, bump: boolean): RegexMatch {
    if (bump) {
      if (start >= end) return RegexMatch.empty;
      start++;
    }
    const view = beginning === 0 && end === text.length ? text : text.slice(beginning, end);
    const regexp = this.compiled.regexp;
    regexp.lastIndex = start - beginning;
    const found = regexp.exec(view);
    if (found === null) return RegexMatch.empty;
    const groups: [number, RegexGroup][] = [];
    for (const number of this.compiled.numbers) {
      if (number === 0) continue;
      const browser = this.compiled.browserIndex.get(number);
      const where = browser === undefined ? undefined : (found as RegExpExecArray & { indices?: ([number, number] | undefined)[] }).indices?.[browser];
      const name = this.compiled.names.get(number)!;
      groups.push([number, where === undefined ? new RegexGroup(text, 0, 0, false, name) : new RegexGroup(text, where[0] + beginning, where[1] - where[0], true, name)]);
    }
    return new RegexMatch(this, text, found.index + beginning, found[0].length, true, groups, beginning, end);
  }

  private start(input: string, start: number | undefined): number {
    if (input == null) throw argumentNull('input');
    const at = start ?? 0;
    if (at < 0 || at > input.length) throw outOfRange('startat', 'Start index cannot be less than 0 or greater than input length.');
    return at;
  }

  isMatch(input: string, start?: number): boolean {
    return this.run(input, this.start(input, start), 0, input.length, false).success;
  }

  match(input: string, start?: number, length?: number): RegexMatch {
    if (length === undefined) return this.run(input, this.start(input, start), 0, input.length, false);
    if (input == null) throw argumentNull('input');
    const beginning = start ?? 0;
    if (beginning < 0 || beginning > input.length) throw outOfRange('startat', 'Start index cannot be less than 0 or greater than input length.');
    if (length < 0 || length > input.length - beginning) throw outOfRange('length', 'Length cannot be less than 0 or exceed input length.');
    return this.run(input, beginning, beginning, beginning + length, false);
  }

  matches(input: string, start?: number): RegexMatchCollection {
    const all: RegexMatch[] = [];
    let match = this.run(input, this.start(input, start), 0, input.length, false);
    while (match.success) {
      all.push(match);
      match = match.nextMatch();
    }
    return new RegexMatchCollection(all);
  }

  count(input: string): number {
    if (input == null) throw argumentNull('input');
    return this.matches(input).count;
  }

  substitution(replacement: string): Substitution {
    if (this.replacement?.text !== replacement) {
      this.replacement = { text: replacement, read: new Substitution(replacement, this, (this.options & ECMASCRIPT) !== 0) };
    }
    return this.replacement.read;
  }

  /** `Replace` with a replacement pattern. */
  replace(input: string, replacement: string, count = -1, start?: number): string {
    if (input == null) throw argumentNull('input');
    if (replacement == null) throw argumentNull('replacement');
    const substitution = this.substitution(replacement);
    return this.replaceEach(input, (match) => substitution.apply(match), count, start, 'replacement');
  }

  /** `Replace` with a `MatchEvaluator`, whose null answer writes nothing. */
  replaceEach(
    input: string,
    evaluator: (match: RegexMatch) => string | null,
    count = -1,
    start?: number,
    parameter = 'evaluator',
  ): string {
    if (input == null) throw argumentNull('input');
    if (evaluator == null) throw argumentNull(parameter);
    if (count < -1) throw outOfRange('count', 'Count cannot be less than -1.');
    const at = this.start(input, start);
    if (count === 0) return input;
    let out = '';
    let last = 0;
    let left = count;
    let match = this.run(input, at, 0, input.length, false);
    while (match.success && left !== 0) {
      out += input.slice(last, match.index) + (evaluator(match) ?? '');
      last = match.index + match.length;
      if (left > 0) left--;
      match = match.nextMatch();
    }
    return out + input.slice(last);
  }

  split(input: string, count = 0, start?: number): string[] {
    if (input == null) throw argumentNull('input');
    if (count < 0) throw outOfRange('count', 'Count cannot be less than -1.');
    const at = this.start(input, start);
    if (count === 1) return [input];
    const out: string[] = [];
    let last = 0;
    let left = count - 1;
    let match = this.run(input, at, 0, input.length, false);
    while (match.success && (count === 0 || left > 0)) {
      out.push(input.slice(last, match.index));
      last = match.index + match.length;
      // A captured group's text goes in after the piece it ended, as .NET's does: the groups that matched.
      out.push(...match.groups.captured());
      left--;
      match = match.nextMatch();
    }
    out.push(input.slice(last));
    return out;
  }
}

// ---- the cache the statics build their regexes through ----------------------------------------------------

/** The patterns built lately, as .NET caches the statics' (`Regex.CacheSize`, 15). */
const cache: { key: string; regex: Regex }[] = [];

function cached(pattern: string, options = 0): Regex {
  if (pattern == null) throw argumentNull('pattern');
  const key = `${options}|${caseBehavior(options)}|${pattern}`;
  const at = cache.findIndex((entry) => entry.key === key);
  if (at >= 0) {
    const [entry] = cache.splice(at, 1);
    cache.unshift(entry);
    return entry.regex;
  }
  const regex = new Regex(pattern, options);
  cache.unshift({ key, regex });
  if (cache.length > 15) cache.pop();
  return regex;
}
