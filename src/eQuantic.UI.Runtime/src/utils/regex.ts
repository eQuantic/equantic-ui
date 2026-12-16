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
 * - `IgnoreCase` is not JavaScript's `i`: each letter and each class takes in the characters .NET's case folding
 *   makes equal to its own, those whose simple lower case is the same, with the Turkish and the other cultures'
 *   dotted and dotless `i` as `RegexCaseBehavior` has them. Measured equal to .NET's over the BMP in the invariant
 *   culture, en-US and tr-TR. So an inline `(?i)` scopes as .NET's does.
 * - The anchors look at `\n` alone: `^` and `$` are lookarounds, `\A`, `\z` and `\Z` too.
 * - .NET's group numbers, the unnamed before the named, are mapped to the `RegExp`'s, through which a match's
 *   groups, a backreference and a replacement read. An atomic group is a lookahead captured and read back.
 *
 * The module is an entry of the runtime's set of its own (`standalone-modules.ts`, #2196): a page that uses a regex
 * imports `Regex` from it, and no other page downloads it. The statics are the class's own, and the classes a page never
 * names as .NET does carry a `Regex` prefix, since the set's names are one namespace and `Group` is the vocabulary's.
 *
 * What the browser cannot match as .NET does is refused when the pattern is built, with a `NotSupportedException`
 * naming the construct, never matched differently: `RightToLeft`, `\G`, a conditional, a balancing group, a group
 * name or number used twice, a backreference under `IgnoreCase` or to a group that may not have matched where it
 * is read, and a capture in a loop that may leave it unset (JavaScript forgets it, .NET keeps the last one).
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
    if (bmp === null) {
      const units: number[] = [];
      for (let unit = 0; unit <= 0xffff; unit++) if (unit < 0xd800 || unit > 0xdfff) units.push(unit);
      bmp = String.fromCharCode(...units);
    }
    const pairs: [number, number][] = [];
    // A position past the surrogates stands for the unit 0x800 further on.
    const unitAt = (position: number): number => (position < 0xd800 ? position : position + 0x800);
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
  /** The explicit name, a number's text included, or null for an unnamed group. */
  readonly name: string | null;
  /** Where its `(` stands, and where its `)` closes it once read. */
  readonly at: number;
  closed: number;
  /** .NET's number, assigned once the whole pattern is read. */
  number: number;
}

type Node =
  | { readonly kind: 'set'; readonly set: Ranges }
  | { readonly kind: 'sequence'; readonly items: Node[] }
  | { readonly kind: 'alternation'; readonly branches: Node[] }
  | { readonly kind: 'group'; readonly capture: CaptureGroup | null; readonly body: Node }
  | { readonly kind: 'look'; readonly behind: boolean; readonly negate: boolean; readonly body: Node }
  | { readonly kind: 'atomic'; readonly body: Node }
  | { readonly kind: 'repeat'; readonly body: Node; readonly min: number; readonly max: number; readonly lazy: boolean }
  | { readonly kind: 'backreference'; readonly name: string | null; readonly number: number; readonly caseless: boolean; readonly at: number }
  | { readonly kind: 'anchor'; readonly which: Anchor };

type Anchor =
  | 'start' | 'lineStart' | 'end' | 'lineEnd' | 'absoluteEnd' | 'endZ'
  | 'boundary' | 'nonBoundary' | 'ecmaBoundary' | 'ecmaNonBoundary';

/** What the pre-scan learned of the groups, for the backreferences to be checked as they are read. */
interface Groups {
  readonly names: Set<string>;
  readonly numbers: Set<number>;
}

const WORD_CHARS = /[\p{L}\p{Mn}\p{Nd}\p{Pc}]/u;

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

/**
 * .NET's grammar, read left to right as `RegexParser` reads it, each error its own, at the offset it reports. The
 * options scope as .NET's: an inline `(?imnsx-imnsx)` reaches the end of its group, `(?imnsx-imnsx:…)` its body.
 */
class Parser {
  private pos = 0;
  private options: number;
  readonly captures: CaptureGroup[] = [];

  constructor(
    private readonly pattern: string,
    options: number,
    private readonly behavior: CaseBehavior,
    /** The groups the pattern holds, known before it is read; null while the pre-scan reads it. */
    private readonly groups: Groups | null,
  ) {
    this.options = options;
  }

  private error(description: string): Error {
    return exception(
      'System.Text.RegularExpressions.RegexParseException',
      `Invalid pattern '${this.pattern}' at offset ${this.pos}. ${description}`,
    );
  }

  private get ecma(): boolean {
    return (this.options & ECMASCRIPT) !== 0;
  }

  private get rest(): number {
    return this.pattern.length - this.pos;
  }

  private peek(): string {
    return this.pattern[this.pos];
  }

  parse(): Node {
    const node = this.alternation(false);
    if (this.pos < this.pattern.length) {
      // Only a `)` stops an alternation at the top.
      this.pos++;
      throw this.error("Too many )'s.");
    }
    return node;
  }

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
    while (true) {
      this.skipPatternSpace();
      if (this.rest === 0) break;
      const ch = this.peek();
      if (ch === '|' || ch === ')') break;
      const atom = this.atom();
      if (atom === null) continue;
      items.push(this.quantified(atom));
    }
    if (items.length === 1) return items[0];
    return { kind: 'sequence', items };
  }

  private skipPatternSpace(): void {
    if ((this.options & IGNORE_WHITESPACE) === 0) return;
    while (this.rest > 0) {
      const ch = this.peek();
      if (isPatternSpace(ch)) {
        this.pos++;
      } else if (ch === '#') {
        while (this.rest > 0 && this.peek() !== '\n') this.pos++;
      } else {
        break;
      }
    }
  }

  /** One atom, or null for what reads as nothing (a comment, an inline option). A quantifier here follows nothing. */
  private atom(): Node | null {
    const ch = this.peek();
    switch (ch) {
      case '*':
      case '+':
      case '?':
        this.pos++;
        throw this.error(`Quantifier '${ch}' following nothing.`);
      case '{':
        if (this.isQuantifier()) {
          this.pos++;
          throw this.error("Quantifier '{x,y}' following nothing.");
        }
        this.pos++;
        return this.literal(0x7b);
      case '(':
        return this.group();
      case '[':
        this.pos++;
        return { kind: 'set', set: this.characterClass() };
      case '\\':
        this.pos++;
        return this.backslash();
      case '^':
        this.pos++;
        return { kind: 'anchor', which: (this.options & MULTILINE) !== 0 ? 'lineStart' : 'start' };
      case '$':
        this.pos++;
        return { kind: 'anchor', which: (this.options & MULTILINE) !== 0 ? 'lineEnd' : 'end' };
      case '.':
        this.pos++;
        return { kind: 'set', set: (this.options & SINGLELINE) !== 0 ? FULL : complement(single(0x0a)) };
      default:
        this.pos++;
        return this.literal(ch.charCodeAt(0));
    }
  }

  private literal(unit: number): Node {
    return { kind: 'set', set: this.caseless(single(unit)) };
  }

  private caseless(set: Ranges): Ranges {
    return (this.options & IGNORE_CASE) !== 0 ? caseless(set, this.behavior) : set;
  }

  /** Whether a `{` here begins `{n}`, `{n,}` or `{n,m}`; anything else is a literal brace. */
  private isQuantifier(): boolean {
    let at = this.pos + 1;
    if (!isDigit(this.pattern[at])) return false;
    while (isDigit(this.pattern[at])) at++;
    if (this.pattern[at] === '}') return true;
    if (this.pattern[at] !== ',') return false;
    at++;
    while (isDigit(this.pattern[at])) at++;
    return this.pattern[at] === '}';
  }

  /** The quantifiers after an atom: one, and then any after it is nested. */
  private quantified(atom: Node): Node {
    this.skipPatternSpace();
    if (this.rest === 0) return atom;
    let min: number;
    let max: number;
    const ch = this.peek();
    if (ch === '*') {
      min = 0;
      max = Infinity;
      this.pos++;
    } else if (ch === '+') {
      min = 1;
      max = Infinity;
      this.pos++;
    } else if (ch === '?') {
      min = 0;
      max = 1;
      this.pos++;
    } else if (ch === '{' && this.isQuantifier()) {
      this.pos++;
      min = this.decimal();
      max = min;
      if (this.peek() === ',') {
        this.pos++;
        max = isDigit(this.peek()) ? this.decimal() : Infinity;
      }
      this.pos++;
      if (max < min) throw this.error('Illegal {x,y} with x > y.');
    } else {
      return atom;
    }
    let lazy = false;
    if (this.rest > 0 && this.peek() === '?') {
      lazy = true;
      this.pos++;
    }
    this.skipPatternSpace();
    if (this.rest > 0) {
      const next = this.peek();
      if (next === '*' || next === '+' || next === '?' || (next === '{' && this.isQuantifier())) {
        this.pos++;
        throw this.error(`Nested quantifier '${next}'.`);
      }
    }
    return { kind: 'repeat', body: atom, min, max, lazy };
  }

  private decimal(): number {
    let value = 0;
    while (isDigit(this.peek())) {
      value = value * 10 + (this.pattern.charCodeAt(this.pos) - 48);
      if (value > 0x7fffffff) throw this.error('CaptureGroup group numbers must be less than or equal to Int32.MaxValue.');
      this.pos++;
    }
    return value;
  }

  // ---- groups ----

  private group(): Node | null {
    const open = this.pos;
    this.pos++;
    if (this.rest === 0 || this.peek() !== '?') {
      if ((this.options & EXPLICIT_CAPTURE) !== 0) return this.closeGroup({ kind: 'group', capture: null, body: this.alternation(true) });
      const capture: CaptureGroup = { name: null, at: open, closed: -1, number: 0 };
      this.captures.push(capture);
      return this.closeGroup({ kind: 'group', capture, body: this.alternation(true) }, capture);
    }
    this.pos++;
    if (this.rest === 0) throw this.error('Unrecognized grouping construct.');
    const ch = this.peek();
    switch (ch) {
      case ':':
        this.pos++;
        return this.closeGroup({ kind: 'group', capture: null, body: this.alternation(true) });
      case '=':
      case '!':
        this.pos++;
        return this.closeGroup({ kind: 'look', behind: false, negate: ch === '!', body: this.alternation(true) });
      case '>':
        this.pos++;
        return this.closeGroup({ kind: 'atomic', body: this.alternation(true) });
      case '#':
        while (this.rest > 0 && this.peek() !== ')') this.pos++;
        if (this.rest === 0) throw this.error('Unterminated (?#...) comment.');
        this.pos++;
        return null;
      case '(':
        throw notSupported('A conditional group, (?(…)…|…),');
      case '<':
      case "'": {
        this.pos++;
        if (ch === '<' && this.rest > 0 && (this.peek() === '=' || this.peek() === '!')) {
          const negate = this.peek() === '!';
          this.pos++;
          return this.closeGroup({ kind: 'look', behind: true, negate, body: this.alternation(true) });
        }
        return this.namedGroup(ch === '<' ? '>' : "'", open);
      }
      default:
        return this.inlineOptions();
    }
  }

  private namedGroup(close: string, open: number): Node {
    const name = this.groupName();
    if (this.rest > 0 && this.peek() === '-') {
      // A balancing group: its names are checked as .NET checks them, and then it is refused.
      this.pos++;
      const other = this.groupName();
      if (this.groups !== null && !this.knownName(other)) throw this.error(`Reference to undefined group name '${other}'.`);
      throw notSupported('A balancing group, (?<name1-name2>…),');
    }
    if (this.rest === 0 || this.peek() !== close) throw this.error('Invalid group name: Group names must begin with a word character.');
    this.pos++;
    const capture: CaptureGroup = { name, at: open, closed: -1, number: 0 };
    this.captures.push(capture);
    return this.closeGroup({ kind: 'group', capture, body: this.alternation(true) }, capture);
  }

  /** A group's name: a number, or word characters that do not start with a digit. */
  private groupName(): string {
    if (this.rest > 0 && isDigit(this.peek())) {
      const number = this.decimal();
      if (number === 0) throw this.error('CaptureGroup number cannot be zero.');
      return String(number);
    }
    const start = this.pos;
    while (this.rest > 0 && isWordChar(this.peek())) this.pos++;
    if (this.pos === start) throw this.error('Invalid group name: Group names must begin with a word character.');
    return this.pattern.slice(start, this.pos);
  }

  private knownName(name: string): boolean {
    if (this.groups === null) return true;
    if (/^\d+$/.test(name)) return this.groups.numbers.has(Number(name));
    return this.groups.names.has(name);
  }

  private closeGroup(node: Node, capture?: CaptureGroup): Node {
    // The alternation stopped at a `)`: it is this group's.
    this.pos++;
    if (capture !== undefined) capture.closed = this.pos;
    return node;
  }

  /** `(?imnsx-imnsx)`, which sets the options to the end of the group, or `(?imnsx-imnsx:…)`, for its body. */
  private inlineOptions(): Node | null {
    let options = this.options;
    let off = false;
    while (this.rest > 0) {
      const ch = this.peek();
      let bit = 0;
      if (ch === '-') {
        off = true;
        this.pos++;
        continue;
      }
      if (ch === 'i') bit = IGNORE_CASE;
      else if (ch === 'm') bit = MULTILINE;
      else if (ch === 'n') bit = EXPLICIT_CAPTURE;
      else if (ch === 's') bit = SINGLELINE;
      else if (ch === 'x') bit = IGNORE_WHITESPACE;
      else break;
      options = off ? options & ~bit : options | bit;
      this.pos++;
    }
    if (this.rest === 0) throw this.error('Unrecognized grouping construct.');
    if (this.peek() === ')') {
      this.pos++;
      this.options = options;
      return null;
    }
    if (this.peek() !== ':') {
      this.pos++;
      throw this.error('Unrecognized grouping construct.');
    }
    this.pos++;
    const saved = this.options;
    this.options = options;
    const body = this.alternation(true);
    this.options = saved;
    return this.closeGroup({ kind: 'group', capture: null, body });
  }

  // ---- escapes ----

  private backslash(): Node {
    if (this.rest === 0) throw this.error('Illegal \\ at end of pattern.');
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
        throw notSupported('\\G');
      case 'w':
      case 'W':
      case 's':
      case 'S':
      case 'd':
      case 'D':
      case 'p':
      case 'P':
        return { kind: 'set', set: this.caseless(this.classEscape()) };
      case 'k':
        return this.namedReference();
      case '<':
      case "'":
        return this.namedReference();
      default:
        if (ch >= '1' && ch <= '9') {
          const reference = this.numberedReference();
          if (reference !== null) return reference;
        }
        return this.literal(this.charEscape());
    }
  }

  /** `\k<name>`, `\k'name'`, and the older `\<name>`. */
  private namedReference(): Node {
    const start = this.pos;
    if (this.peek() === 'k') this.pos++;
    const open = this.rest > 0 ? this.peek() : '';
    if (open !== '<' && open !== "'") {
      if (this.pattern[start] === 'k') throw this.error('Malformed \\k<...> named back reference.');
      this.pos = start;
      return this.literal(this.charEscape());
    }
    this.pos++;
    const name = this.groupName();
    const close = open === '<' ? '>' : "'";
    if (this.rest === 0 || this.peek() !== close) throw this.error('Malformed \\k<...> named back reference.');
    this.pos++;
    if (!this.knownName(name)) {
      throw this.error(/^\d+$/.test(name) ? `Reference to undefined group number ${name}.` : `Reference to undefined group name '${name}'.`);
    }
    return this.reference(name);
  }

  /** `\1` to `\9` and more digits: a group's number, or, past nine and undefined, an octal escape. */
  private numberedReference(): Node | null {
    const start = this.pos;
    if (this.ecma) {
      // ECMAScript: the longest run of digits that names a group.
      let number = -1;
      let value = 0;
      let end = this.pos;
      while (isDigit(this.peek())) {
        value = value * 10 + (this.pattern.charCodeAt(this.pos) - 48);
        this.pos++;
        if (this.groups === null || this.groups.numbers.has(value)) {
          number = value;
          end = this.pos;
        }
      }
      this.pos = end;
      if (number >= 0) return this.reference(String(number));
      this.pos = start;
      return null;
    }
    const number = this.decimal();
    if (this.groups === null || this.groups.numbers.has(number)) return this.reference(String(number));
    if (number <= 9) throw this.error(`Reference to undefined group number ${number}.`);
    this.pos = start;
    return null;
  }

  private reference(name: string): Node {
    return {
      kind: 'backreference',
      name: /^\d+$/.test(name) ? null : name,
      number: /^\d+$/.test(name) ? Number(name) : 0,
      caseless: (this.options & IGNORE_CASE) !== 0,
      at: this.pos,
    };
  }

  /** `\w \W \s \S \d \D \p{…} \P{…}`, as a set. */
  private classEscape(): Ranges {
    const ch = this.pattern[this.pos++];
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
    if (this.peek() !== '{') throw this.error('Malformed \\p{X} character escape.');
    this.pos++;
    const start = this.pos;
    while (this.rest > 0 && this.peek() !== '}') {
      const ch = this.peek();
      if (!(isWordChar(ch) || ch === '-')) throw this.error('Malformed \\p{X} character escape.');
      this.pos++;
    }
    const name = this.pattern.slice(start, this.pos);
    if (this.rest === 0) throw this.error('Incomplete \\p{X} character escape.');
    this.pos++;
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
  private charEscape(inClass = false): number {
    if (this.rest === 0) throw this.error('Illegal \\ at end of pattern.');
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
        if (inClass) return 0x08;
        break;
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

  /** A `[…]` class, the `[` read: its members, a leading `^`, ranges, and a trailing `-[…]` subtracted. */
  private characterClass(): Ranges {
    let negate = false;
    if (this.rest > 0 && this.peek() === '^') {
      negate = true;
      this.pos++;
    }
    const pairs: [number, number][] = [];
    let set: Ranges = NONE;
    let first = true;
    let subtracted: Ranges | null = null;
    while (true) {
      if (this.rest === 0) throw this.error('Unterminated [] set.');
      let ch = this.peek();
      if (ch === ']' && !first) {
        this.pos++;
        break;
      }
      first = false;
      if (ch === '-' && this.pattern[this.pos + 1] === '[' && (pairs.length > 0 || set.length > 0)) {
        this.pos += 2;
        subtracted = this.characterClass();
        if (this.rest === 0 || this.peek() !== ']') throw this.error('A subtraction must be the last element in a character class.');
        this.pos++;
        break;
      }
      this.pos++;
      let low: number;
      if (ch === '\\') {
        if (this.rest === 0) throw this.error('Illegal \\ at end of pattern.');
        ch = this.peek();
        if ('wWsSdDpP'.includes(ch)) {
          const escaped = this.classEscape();
          if (this.rest > 1 && this.peek() === '-' && this.pattern[this.pos + 1] !== ']' && this.pattern[this.pos + 1] !== '[') {
            this.pos++;
            throw this.error(`Cannot include class \\${ch} in character range.`);
          }
          set = union(set, escaped);
          continue;
        }
        low = this.charEscape(true);
      } else {
        low = ch.charCodeAt(0);
      }
      if (this.rest > 1 && this.peek() === '-' && this.pattern[this.pos + 1] !== ']') {
        if (this.pattern[this.pos + 1] === '[') {
          pairs.push([low, low]);
          continue;
        }
        this.pos++;
        let high: number;
        const next = this.pattern[this.pos++];
        if (next === '\\') {
          if (this.rest > 0 && 'wWsSdDpP'.includes(this.peek())) {
            this.pos++;
            throw this.error(`Cannot include class \\${this.pattern[this.pos - 1]} in character range.`);
          }
          high = this.charEscape(true);
        } else {
          high = next.charCodeAt(0);
        }
        if (high < low) throw this.error('[x-y] range in reverse order.');
        pairs.push([low, high]);
      } else {
        pairs.push([low, low]);
      }
    }
    // The case is taken in before a negation, as .NET adds a class's case peers to its members: `[^a]` under
    // IgnoreCase refuses the `A` too.
    let result = this.caseless(union(set, normalize(pairs)));
    if (negate) result = complement(result);
    if (subtracted !== null) result = intersect(result, complement(subtracted));
    return result;
  }
}

// ---- the groups' numbers -------------------------------------------------------------------------------------

/**
 * .NET's numbers for the captures (`RegexParser.AssignNameSlots`): a name that is a number keeps it, the unnamed
 * groups are numbered from 1 in the order they open, and the named ones after them, each taking the lowest number
 * left. A number or a name two groups share is refused: the browser keeps each group apart.
 */
function assignNumbers(captures: CaptureGroup[], strict: boolean): void {
  const used = new Set<number>();
  const shared = (): void => {
    if (strict) throw notSupported('A group number or name two groups share');
  };
  for (const capture of captures) {
    if (capture.name !== null && /^\d+$/.test(capture.name)) {
      capture.number = Number(capture.name);
      if (used.has(capture.number)) shared();
      used.add(capture.number);
    }
  }
  let next = 1;
  for (const capture of captures) {
    if (capture.name !== null) continue;
    capture.number = next++;
    if (used.has(capture.number)) shared();
    used.add(capture.number);
  }
  const named = new Map<string, number>();
  for (const capture of captures) {
    if (capture.name === null || /^\d+$/.test(capture.name)) continue;
    const known = named.get(capture.name);
    if (known !== undefined) {
      // .NET gives a name used again the number it took the first time.
      shared();
      capture.number = known;
      continue;
    }
    while (used.has(next)) next++;
    capture.number = next++;
    used.add(capture.number);
    named.set(capture.name, capture.number);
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

function walk(node: Node, path: Node[], visit: (placed: Placed) => void): void {
  visit({ node, path });
  const below = [...path, node];
  switch (node.kind) {
    case 'sequence':
      for (const item of node.items) walk(item, below, visit);
      break;
    case 'alternation':
      for (const branch of node.branches) walk(branch, below, visit);
      break;
    case 'group':
    case 'look':
    case 'atomic':
    case 'repeat':
      walk(node.body, below, visit);
      break;
  }
}

/**
 * The refusals the parse cannot see, read over the whole tree once the numbers are known: a backreference the
 * browser would read where .NET fails, or under `IgnoreCase`, which only JavaScript's `i` could compare; and a
 * capture in a loop that may leave it unset, which JavaScript forgets and .NET keeps.
 */
function refuseWhatDiffers(root: Node, captures: CaptureGroup[], ecma: boolean): void {
  const placed: Placed[] = [];
  walk(root, [], (item) => placed.push(item));
  const groupOf = new Map<number, Placed>();
  for (const item of placed) {
    if (item.node.kind === 'group' && item.node.capture !== null) groupOf.set(item.node.capture.number, item);
  }
  const numberOf = (name: string): number => captures.find((capture) => capture.name === name)?.number ?? -1;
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
    if (ecma) continue;
    const number = node.name !== null ? numberOf(node.name) : node.number;
    const group = groupOf.get(number);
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

function write(root: Node, captures: readonly CaptureGroup[]): Written {
  let next = 1;
  const groups = new Map<number, number>();
  let wordSource: string | null = null;
  const words = (): string => (wordSource ??= classSource(boundaryWordClass()));
  const ecmaWords = (): string => classSource(ECMA_WORD);
  // A single unit, a class or a group needs no group around it to be repeated.
  const quantifiable = (node: Node, source: string): string =>
    node.kind === 'set' || (node.kind === 'group' && node.capture !== null) ? source : `(?:${source})`;
  const emit = (node: Node): string => {
    switch (node.kind) {
      case 'set':
        return classSource(node.set);
      case 'sequence':
        return node.items.map(emit).join('');
      case 'alternation':
        return `(?:${node.branches.map(emit).join('|')})`;
      case 'group': {
        if (node.capture === null) return `(?:${emit(node.body)})`;
        groups.set(node.capture.number, next++);
        return `(${emit(node.body)})`;
      }
      case 'look':
        return `(?${node.behind ? '<' : ''}${node.negate ? '!' : '='}${emit(node.body)})`;
      case 'atomic': {
        // What the body matched first is taken whole: a lookahead captures it and a backreference consumes it.
        const index = next++;
        // In a group of its own, so a digit written after it is not read as part of its number.
        return `(?=(${emit(node.body)}))(?:\\${index})`;
      }
      case 'repeat': {
        const body = quantifiable(node.body, emit(node.body));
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
        // A name is read as the number .NET gave its group.
        const number = node.name === null ? node.number : (captures.find((capture) => capture.name === node.name)?.number ?? 0);
        return `(?:\\${groups.get(number) ?? 0})`;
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
  emit(root);
  next = 1;
  const source = emit(root);
  return { source, groups };
}

// ---- the compiled pattern ------------------------------------------------------------------------------------

interface Compiled {
  readonly regexp: RegExp;
  /** For each of .NET's group numbers, in order, the browser's. */
  readonly numbers: number[];
  readonly browserIndex: Map<number, number>;
  /** The names .NET gives the groups, by number. */
  readonly names: Map<number, string>;
  readonly numberByName: Map<string, number>;
}

function compile(pattern: string, options: number): Compiled {
  if ((options & RIGHT_TO_LEFT) !== 0) throw notSupported('RegexOptions.RightToLeft');
  const behavior = caseBehavior(options);
  // A pre-scan finds the groups, for a backreference read before its group to be checked as .NET checks it.
  let groups: Groups | null = null;
  try {
    const scan = new Parser(pattern, options, behavior, null);
    scan.parse();
    assignNumbers(scan.captures, false);
    groups = {
      names: new Set(scan.captures.filter((c) => c.name !== null && !/^\d+$/.test(c.name)).map((c) => c.name!)),
      numbers: new Set([0, ...scan.captures.map((c) => c.number)]),
    };
  } catch {
    groups = { names: new Set(), numbers: new Set([0]) };
  }
  const parser = new Parser(pattern, options, behavior, groups);
  const root = parser.parse();
  assignNumbers(parser.captures, true);
  refuseWhatDiffers(root, parser.captures, (options & ECMASCRIPT) !== 0);
  const written = write(root, parser.captures);
  const names = new Map<number, string>([[0, '0']]);
  const numberByName = new Map<string, number>([['0', 0]]);
  for (const capture of parser.captures) {
    const name = capture.name !== null && !/^\d+$/.test(capture.name) ? capture.name : String(capture.number);
    names.set(capture.number, name);
    numberByName.set(name, capture.number);
  }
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

/** `GroupCollection`: a match's groups by .NET's number or by name, in the order of the numbers. */
export class RegexGroupCollection {
  constructor(
    private readonly all: readonly RegexGroup[],
    private readonly numbers: readonly number[],
  ) {}

  get count(): number {
    return this.all.length;
  }

  item(key: number | string): RegexGroup {
    if (typeof key === 'number') {
      const at = this.numbers.indexOf(key);
      return at < 0 ? MISSING : this.all[at];
    }
    if (key == null) throw argumentNull('name');
    return this.all.find((group) => group.name === key) ?? MISSING;
  }

  containsKey(key: string): boolean {
    if (key == null) throw argumentNull('key');
    return this.all.some((group) => group.name === key);
  }

  get keys(): string[] {
    return this.all.map((group) => group.name);
  }

  get values(): RegexGroup[] {
    return [...this.all];
  }

  /** The group of the highest number, which `$+` writes. */
  last(): RegexGroup {
    return this.all[this.all.length - 1];
  }

  [Symbol.iterator](): Iterator<RegexGroup> {
    return this.all[Symbol.iterator]();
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
    this.groups = new RegexGroupCollection([this, ...groups.map(([, group]) => group)], [0, ...groups.map(([number]) => number)]);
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
      throw exception('System.NotSupportedException', 'Result cannot be called on a failed RegexMatch.');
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

const SPECIALS: Record<string, Part> = {
  '&': { group: 0 },
  '`': { special: 'left' },
  "'": { special: 'right' },
  '+': { special: 'last' },
  _: { special: 'whole' },
};

/** A replacement read by .NET's rules (`RegexParser.ScanReplacement`), against the groups of one regex. */
class Substitution {
  private readonly parts: Part[] = [];

  constructor(replacement: string, regex: Regex, ecma: boolean) {
    let text = '';
    let pos = 0;
    while (pos < replacement.length) {
      const ch = replacement[pos++];
      if (ch !== '$' || pos >= replacement.length) {
        text += ch;
        continue;
      }
      const back = pos;
      let next = replacement[pos];
      const angled = next === '{' && replacement.length - pos > 1;
      if (angled) next = replacement[++pos];
      let part: Part | null = null;
      if (isDigit(next)) {
        if (!angled && ecma) {
          // ECMAScript: the longest run of digits that names a group.
          let value = 0;
          let end = -1;
          while (isDigit(replacement[pos])) {
            value = value * 10 + (replacement.charCodeAt(pos) - 48);
            pos++;
            if (regex.hasGroup(value)) {
              part = { group: value };
              end = pos;
            }
          }
          if (end >= 0) pos = end;
        } else {
          let value = 0;
          while (isDigit(replacement[pos])) value = value * 10 + (replacement.charCodeAt(pos++) - 48);
          if ((!angled || replacement[pos++] === '}') && regex.hasGroup(value)) part = { group: value };
        }
      } else if (angled && next !== undefined && isWordChar(next)) {
        const start = pos;
        while (pos < replacement.length && isWordChar(replacement[pos])) pos++;
        const name = replacement.slice(start, pos);
        if (replacement[pos++] === '}') {
          const number = regex.groupNumberFromName(name);
          if (number >= 0) part = { group: number };
        }
      } else if (!angled && next === '$') {
        pos++;
        text += '$';
        continue;
      } else if (!angled && next in SPECIALS) {
        pos++;
        part = SPECIALS[next];
      }
      if (part === null) {
        // Not one of .NET's: the `$` is text, and what follows it is read again as text.
        pos = back;
        text += '$';
        continue;
      }
      if (text.length > 0) this.parts.push({ text });
      text = '';
      this.parts.push(part);
    }
    if (text.length > 0) this.parts.push({ text });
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
  private readonly substitutions = new Map<string, Substitution>();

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
    const parser = new Parser(str, 0, 'invariant', null);
    let out = '';
    let pos = 0;
    while (pos < str.length) {
      if (str[pos] !== '\\') {
        out += str[pos++];
        continue;
      }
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

  groupNumberFromName(name: string): number {
    if (name == null) throw argumentNull('name');
    const known = this.compiled.numberByName.get(name);
    if (known !== undefined) return known;
    if (/^\d+$/.test(name) && this.compiled.names.has(Number(name))) return Number(name);
    return -1;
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
      const browser = this.compiled.browserIndex.get(number) ?? 0;
      const where = (found as RegExpExecArray & { indices?: ([number, number] | undefined)[] }).indices?.[browser];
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
    let known = this.substitutions.get(replacement);
    if (known === undefined) {
      known = new Substitution(replacement, this, (this.options & ECMASCRIPT) !== 0);
      this.substitutions.set(replacement, known);
    }
    return known;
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
      for (const group of match.groups.values.slice(1)) {
        if (group.success) out.push(group.value);
      }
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
