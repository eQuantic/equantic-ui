import { describe, expect, it } from 'vitest';
import { Regex } from './regex';

/** The matches of a pattern as `index:length`, the way #1131 measured .NET's. */
const spans = (pattern: string, input: string, options = 0): string =>
  [...new Regex(pattern, options).matches(input)].map((m) => `${m.index}:${m.length}`).join(' ');

const MULTILINE = 2;
const IGNORE_CASE = 1;
const CULTURE_INVARIANT = 512;
const ECMASCRIPT = 256;
const NON_BACKTRACKING = 1024;

describe('a pattern read as .NET reads it (#1131)', () => {
  it.each([
    ['\\w+', 'café naïve 日本 x_1', '0:4 5:5 11:2 14:3'],
    ['\\d+', '٣٤ 12 ２', '0:2 3:2 6:1'],
    ['a\\sb', 'a b a b a b', '0:3 4:3 8:3'],
    ['^\\s*if', 'if\n  if\nx if', '0:2 3:4'],
    ['x$', 'ax\r\nbx\ncx', '5:1 8:1'],
    ['a.b', 'a\rb a\nb axb', '0:3 8:3'],
    ['(?<n>ab)\\k<n>', 'abab ab', '0:4'],
    ['(?<=a)b', 'ab cb ab', '1:1 7:1'],
    ['(?i)abc', 'ABC abc', '0:3 4:3'],
    ['\\p{L}+', 'abc éé 12', '0:3 4:2'],
    ['a{,3}', 'a{,3} aaa', '0:5'],
    ['\\Afoo', 'foo foo', '0:3'],
    ['foo\\z', 'foo foo', '4:3'],
    ['[a-z-[aeiou]]+', 'hello world', '0:1 2:2 6:1 8:3'],
    ['\\u0041', 'ABA', '0:1 2:1'],
    ['a(?#note)b', 'ab', '0:2'],
    ['<.+?>', '<a><b>', '0:3 3:3'],
    ['^.$', '😀', ''],
    ['a|', 'ba', '0:0 1:1 2:0'],
    ['b\\Z', 'ab\n', '1:1'],
    ['\\bfoo\\b', 'foo foofoo _foo foo', '0:3 16:3'],
  ])('%s over %j', (pattern, input, expected) => {
    expect(spans(pattern, input, MULTILINE)).toBe(expected);
  });

  it('folds case as .NET does, the Kelvin sign a k and the invariant culture no dotted capital I', () => {
    expect(spans('k', 'K k K', IGNORE_CASE | MULTILINE)).toBe('0:1 2:1 4:1');
    expect(spans('i', 'I ı İ i', IGNORE_CASE | MULTILINE | CULTURE_INVARIANT)).toBe('0:1 6:1');
    expect(spans('straße', 'STRASSE Straße', IGNORE_CASE | MULTILINE)).toBe('8:6');
  });

  it('reads a cased category as all three under IgnoreCase, and ECMAScript’s \\w with the dotted capital I', () => {
    expect(spans('\\p{Lu}+', 'éiıéab', IGNORE_CASE | CULTURE_INVARIANT)).toBe('0:6');
    expect(spans('\\w', 'İ', ECMASCRIPT)).toBe('0:1');
  });

  it('folds no class that stands alone, and folds one in brackets', () => {
    const both = ECMASCRIPT | IGNORE_CASE;
    expect(spans('\\W', 'kK\u212a', both)).toBe('2:1');
    expect(spans('\\w', 'kK\u212a', both)).toBe('0:1 1:1');
    expect(spans('[\\w]', 'kK\u212a', both)).toBe('0:1 1:1 2:1');
  });

  it('takes a class’s case in before negating it', () => {
    expect(new Regex('[^a]', IGNORE_CASE).isMatch('A')).toBe(false);
  });

  it('takes a `-` after a class or a range as a member', () => {
    expect(new Regex('[\\w-.]+').match('ana.b-c@x').value).toBe('ana.b-c');
    expect(new Regex('[a-c-x]+').match('zb-xz').value).toBe('b-x');
    expect(() => new Regex('[a-\\w]')).toThrow('Cannot include class \\w in character range.');
  });

  it('reads a comment as nothing, between a letter and its quantifier too', () => {
    expect(new Regex('a(?#one letter)*b').match('aaab').value).toBe('aaab');
  });

  it('reports the malformed escape, class or comment its first reading meets', () => {
    expect(() => new Regex('*a\\q')).toThrow("Invalid pattern '*a\\q' at offset 4. Unrecognized escape sequence \\q.");
    expect(() => new Regex('a**')).toThrow("Nested quantifier '*'.");
  });

  it('scopes an inline option to its group', () => {
    expect(Regex.isMatch('aB', 'a(?i)b')).toBe(true);
    expect(Regex.isMatch('AB', '(?i:a)b')).toBe(false);
  });

  it('reads ECMAScript’s classes when asked to', () => {
    expect(spans('\\w+', 'café naïve 日本 x_1', ECMASCRIPT)).toBe('0:3 5:2 8:2 14:3');
    expect(spans('a\\sb', 'a b a b a b', ECMASCRIPT)).toBe('8:3');
  });
});

describe('the groups, numbered as .NET numbers them', () => {
  it('puts the unnamed groups before the named ones', () => {
    const match = Regex.match('abcd', '(?<x>a)(b)(?<y>c)(d)');
    expect(match.groups.item(1).value).toBe('b');
    expect(match.groups.item(3).value).toBe('a');
    expect(match.groups.item('y').value).toBe('c');
    expect(new Regex('(?<x>a)(b)(?<y>c)(d)').getGroupNames()).toEqual(['0', '1', '2', 'x', 'y']);
    expect(new Regex('(?<5>a)(b)').getGroupNumbers()).toEqual([0, 1, 5]);
  });

  it('answers a missing group unmatched, and a failed match with one group', () => {
    const missing = Regex.match('ab', '(a)').groups.item('nope');
    expect([missing.success, missing.value, missing.index, missing.name]).toEqual([false, '', 0, '']);
    const failed = Regex.match('x', 'a');
    expect([failed.success, failed.index, failed.length, failed.value, failed.groups.count]).toEqual([false, 0, 0, '', 1]);
  });

  it('reads a name as a number where .NET keeps no names: every group unnamed, and no gap', () => {
    const asked = (pattern: string) => {
      const regex = new Regex(pattern);
      const { groups } = regex.match('ab');
      return ['0', '1', '01', '2', '3', '03', 'x', ' 1', '4294967296'].map(
        (name) => `${regex.groupNumberFromName(name)}${groups.containsKey(name) ? groups.item(name).value : '-'}`,
      );
    };
    expect(asked('(a)(b)')).toEqual(['0ab', '1a', '1a', '2b', '-1-', '-1-', '-1-', '-1-', '-1-']);
    expect(asked('(?<x>a)(b)')).toEqual(['0ab', '1b', '-1-', '-1-', '-1-', '-1-', '2a', '-1-', '-1-']);
    expect(asked('(?<3>a)(b)')).toEqual(['0ab', '1b', '-1-', '-1-', '3a', '-1-', '-1-', '-1-', '-1-']);
  });

  it('reads an atomic group as a whole', () => {
    expect(Regex.isMatch('aaa', '^(?>a+)a$')).toBe(false);
    expect(Regex.isMatch('aaa', '^(?:a+)a$')).toBe(true);
    expect(Regex.isMatch('a1', '^(?>a)1$')).toBe(true);
  });

  it('reads an atomic group in a lookbehind from the right, as both engines do', () => {
    const found = (pattern: string, text: string) => [...new Regex(pattern).matches(text)].map((match) => match.index);
    expect(found('(?<=(?>ab))c', 'abc abc')).toEqual([2, 6]);
    expect(found('(?<!(?>ab))c', 'abc xbc')).toEqual([6]);
    expect(found('(?<=(?>a+)b)c', 'aabc bc')).toEqual([3]);
    expect(found('(?<=x(?>a|ab)c)d', 'xabcd xacd')).toEqual([4, 9]);
    expect(found('(?<=(?=(?>ab))a)b', 'ab b')).toEqual([1]);
  });
});

describe('a group only the first reading counts', () => {
  // .NET's first reading closes `[a-[](]]` at its first `]`, and counts the `(` after it as a group nothing captures.
  it('has its number and never matches, and the groups after it keep theirs', () => {
    const match = new Regex('[a-[](]](?<n>x)(y)').match('axy');
    expect(new Regex('[a-[](]](?<n>x)(y)').getGroupNames()).toEqual(['0', '1', '2', 'n']);
    expect([match.groups.item(1).value, match.groups.item(2).success, match.groups.item('n').value]).toEqual(['y', false, 'x']);
    expect(Regex.replace('axy', '[a-[](]](?<n>x)(y)', '${n}$1[$2]')).toBe('xy[]');
  });

  it('keeps a name of its own', () => {
    expect(new Regex('[a-[](?<q>]](?<n>x)').match('ax').groups.item('q').success).toBe(false);
    expect(new Regex('[a-[](?<q>]](?<n>x)').match('ax').groups.item('n').value).toBe('x');
  });
});

describe('matching walks the text as .NET walks it', () => {
  it('steps past an empty match', () => {
    expect(new Regex('a*').matches('aaa').count).toBe(2);
    expect(Regex.count('aaa', 'a*')).toBe(2);
  });

  it('starts where it is told, its anchors and lookbehinds at the edges of what it reads', () => {
    expect(new Regex('^ab').match('xxabyy', 2).success).toBe(false);
    const inside = new Regex('^ab$').match('xxabyy', 2, 2);
    expect([inside.success, inside.index]).toEqual([true, 2]);
    expect(new Regex('(?<=x)ab').match('xxabyy', 2).index).toBe(2);
    expect(new Regex('(?<=x)ab').match('xxabyy', 2, 2).success).toBe(false);
  });
});

describe('groups whose numbers leave a gap', () => {
  it('walks and splits them by number, as .NET does', () => {
    const match = new Regex('(?<2>b)').match('abc');
    expect(match.groups.item(2).value).toBe('b');
    expect([...match.groups].map((group) => group.success)).toEqual([true, false]);
    expect(new Regex('(?<2>b)').split('abc')).toEqual(['a', '', 'c']);
  });
});

describe('a replacement read by .NET’s rules', () => {
  it.each([
    ['John Smith', '(\\w+) (\\w+)', '$2, $1', 'Smith, John'],
    ['ab', '(a)(x)?(b)?', '[$+]', '[b]'],
    ['ab', '(a)', '[$10]', '[$10]b'],
    ['ab', '(a)', '[${nope}]', '[${nope}]b'],
    ['xay', 'a', '[$_|$`|$\']', 'x[xay|x|y]y'],
  ])('%j by %j with %j', (input, pattern, replacement, expected) => {
    expect(Regex.replace(input, pattern, replacement)).toBe(expected);
  });

  it('reads the whole match as nothing while it is matched, under ECMAScript', () => {
    expect(Regex.replace('a\0a', '\\k<0>a', '-', ECMASCRIPT)).toBe('-\0-');
  });

  it('reads the longest group number under ECMAScript', () => {
    expect(Regex.replace('ab', '(a)', '[$10]', ECMASCRIPT)).toBe('[a0]b');
  });

  it('reads another replacement for the same pattern', () => {
    const pattern = new Regex('(a)');
    expect(['$1!', '[$&]', '$1!'].map((replacement) => pattern.replace('ab', replacement))).toEqual(['a!b', '[a]b', 'a!b']);
  });

  it('counts and starts where it is told', () => {
    expect(new Regex('a').replace('aaaa', 'b', 2, 1)).toBe('abba');
  });

  it('hands each match to an evaluator, a null answer writing nothing', () => {
    expect(new Regex('a').replaceEach('abc', () => null)).toBe('bc');
  });
});

describe('Split, Escape and Unescape', () => {
  it('puts the captured groups in, and splits on an empty pattern at every place', () => {
    expect(Regex.split('a1b22c', '(\\d)(\\d)?')).toEqual(['a', '1', 'b', '2', '2', 'c']);
    expect(Regex.split('abc', '')).toEqual(['', 'a', 'b', 'c', '']);
  });

  it('escapes what .NET escapes', () => {
    expect(Regex.escape('a.b*c+d?e|f{g}h[i]j(k)l^m$n#o p\tq\nr\\s"t\'u-v/w')).toBe(
      'a\\.b\\*c\\+d\\?e\\|f\\{g}h\\[i]j\\(k\\)l\\^m\\$n\\#o\\ p\\tq\\nr\\\\s"t\'u-v/w',
    );
    expect(Regex.unescape('a\\.b\\tc\\x41\\u0042\\101\\n')).toBe('a.b\tcABA\n');
  });
});

describe('what cannot cross is refused', () => {
  it('refuses a backreference a loop reads before its group closes, under ECMAScript', () => {
    expect(() => new Regex('([a-c](?!\\z\\1)){1,2}', 256)).toThrow('does not cross to the browser');
    expect(new Regex('(a)\\1', 256).isMatch('aa')).toBe(true);
  });

  const thrown = (build: () => unknown): string => {
    try {
      build();
      return 'no';
    } catch (error) {
      return `${(error as Error).name}: ${(error as Error).message}`;
    }
  };

  it.each([
    ['[', "Invalid pattern '[' at offset 1. Unterminated [] set."],
    ['(', "Invalid pattern '(' at offset 1. Not enough )'s."],
    [')', "Invalid pattern ')' at offset 1. Too many )'s."],
    ['*a', "Invalid pattern '*a' at offset 1. Quantifier '*' following nothing."],
    ['a**', "Invalid pattern 'a**' at offset 3. Nested quantifier '*'."],
    ['[z-a]', "Invalid pattern '[z-a]' at offset 4. [x-y] range in reverse order."],
    ['\\1', "Invalid pattern '\\1' at offset 2. Reference to undefined group number 1."],
    ['\\q', "Invalid pattern '\\q' at offset 2. Unrecognized escape sequence \\q."],
    ['\\x4', "Invalid pattern '\\x4' at offset 2. Insufficient or invalid hexadecimal digits."],
    ['(?#x', "Invalid pattern '(?#x' at offset 4. Unterminated (?#...) comment."],
    ['a{2,1}', "Invalid pattern 'a{2,1}' at offset 6. Illegal {x,y} with x > y."],
    ['\\k<nope>', "Invalid pattern '\\k<nope>' at offset 8. Reference to undefined group name 'nope'."],
    ['\\p{Nope}', "Invalid pattern '\\p{Nope}' at offset 8. Unknown property 'Nope'."],
    ['a(?', "Invalid pattern 'a(?' at offset 3. Unrecognized grouping construct."],
  ])('%j as .NET refuses it', (pattern, message) => {
    expect(thrown(() => new Regex(pattern))).toBe(`RegexParseException: ${message}`);
  });

  it.each([
    ['(?:(a)|b)+', 'a group a loop may leave unset, which the browser forgets'],
    ['^(a)?\\1b$', 'a backreference to a group that may not have matched'],
    ['(a)\\1', 'a backreference under IgnoreCase'],
    ['(a?)*', 'a loop whose body may match nothing'],
  ])('%j, %s', (pattern, _why) => {
    const options = pattern === '(a)\\1' ? IGNORE_CASE : 0;
    expect(thrown(() => new Regex(pattern, options))).toMatch(/^NotSupportedException: /);
  });

  it.each([
    ['(?=a)', 'positive lookahead (?= pattern) or positive lookbehind (?<= pattern)'],
    ['(?<!a)b', 'negative lookahead (?! pattern) or negative lookbehind (?<! pattern)'],
    ['(?>a+)b', 'atomic subexpressions (?> pattern)'],
    ['(a)(?=b)\\1', 'backreference (\\ number)'],
    ['((?>a)(?!b))', 'negative lookahead (?! pattern) or negative lookbehind (?<! pattern)'],
    ['(?>(?=a))', 'atomic subexpressions (?> pattern)'],
  ])('%j under NonBacktracking, as .NET refuses it', (pattern, construct) => {
    expect(thrown(() => new Regex(pattern, NON_BACKTRACKING))).toBe(
      `NotSupportedException: RegexOptions.NonBacktracking is not supported in conjunction with expressions containing: '${construct}'.`,
    );
    expect(thrown(() => new Regex(pattern))).toBe('no');
  });

  it('takes under NonBacktracking what .NET takes, a lookahead that never matches too', () => {
    expect(spans('a+\\b|(?!)', 'b aa', NON_BACKTRACKING)).toBe('2:2');
  });

  it('refuses options .NET refuses', () => {
    expect(thrown(() => new Regex('a', 4096))).toBe(
      "ArgumentOutOfRangeException: Specified argument was out of the range of valid values. (Parameter 'options')",
    );
    expect(thrown(() => new Regex('a', ECMASCRIPT | 16))).toMatch(/ArgumentOutOfRangeException/);
  });
});
