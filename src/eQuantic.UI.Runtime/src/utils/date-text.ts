/**
 * A date's text, as .NET writes it for the type it is: a standard specifier, a picture, or its own with neither, in the
 * culture's patterns, names and calendar. A date hands over its clock time and what reads its zone ({@link DateToWrite}), and
 * asks for its text here: nothing in this module names a class, and only a page with a date brings it (#3044).
 */
import { calendarOf, LAST_DAY, type Calendar, type CalendarDate } from './calendar';
import type { DatePatternName, DateTimeFormatData } from './culture';
import type { DateTimeKind } from './datetime';
import { exception } from './exceptions';
import { activeFormatLocale, cultureFormat } from './format-culture';

/** .NET's FormatException for a date format its type does not take or a picture it cannot read. */
const BAD_DATE_FORMAT = 'Input string was not in a correct format.';

/** The error .NET throws for a date format it refuses: its FormatException. */
function formatError(message: string): Error {
  return exception('System.FormatException', message);
}

/** The .NET type a date's text is drawn for: what it may be asked for, and what it writes with none. */
type DateType = 'dateTime' | 'dateOnly' | 'timeOnly' | 'dateTimeOffset';

/**
 * A date as its text is drawn from: the clock time it shows, in ticks from 0001-01-01, and what reads its zone. A `DateOnly`
 * is its day at midnight and a `TimeOnly` its time on the first day, which is what .NET formats them as, and a
 * `DateTimeOffset` its own clock with its offset (#469).
 */
export interface DateToWrite {
  readonly type: DateType;
  readonly ticks: bigint;
  /** A DateTime's kind, which its round trip, `K` and `U` read (#606). Every other date is of no kind: a DateOnly and a
   * TimeOnly, which .NET formats as a DateTime of none, and a DateTimeOffset, which writes its own offset instead. */
  readonly kind: DateTimeKind;
  /** The offset east of UTC, in ticks, asked only by what writes it (`z`, `K`, `o`, `U`): a DateTimeOffset's own, nothing
   * for a UTC time, and for any other the browser's zone's at that clock time, as `TimeZoneInfo.GetUtcOffset` reads it, a
   * repeated hour marked as its daylight occurrence taking the daylight one (`utcOffsetOf`, #606). */
  readonly offset: () => bigint;
}

/**
 * The date as every reader below asks it. `date` is a native Date whose UTC fields ARE the wall-clock parts to print, so no
 * time zone can move them: a LOCAL Date built from a value's parts was normalised by the host's zone, and in a
 * spring-forward gap 2026-03-08 02:30 in New York became 03:30 (found in review, #472). `Intl` is told the zone is UTC.
 */
interface Clock extends DateToWrite {
  readonly date: Date;
}

const TICKS_PER_SECOND = 10_000_000n;
const TICKS_PER_MILLISECOND = 10_000n;
const TICKS_PER_MINUTE = 600_000_000n;
const TICKS_PER_DAY = 864_000_000_000n;

/** The last tick of the calendar, DateTime.MaxValue, which a conversion to UTC stays below. */
const LAST_TICK = BigInt(LAST_DAY + 1) * TICKS_PER_DAY - 1n;

/** 0001-01-01, in the milliseconds a native Date counts. */
const FIRST_WALL = -62_135_596_800_000;

function clockOf(moment: DateToWrite): Clock {
  return { ...moment, date: new Date(FIRST_WALL + Number(moment.ticks / TICKS_PER_MILLISECOND)) };
}

/** The fraction of a second as the seven digits `f` and `o` write. */
function sevenDigits(moment: DateToWrite): string {
  return (moment.ticks % TICKS_PER_SECOND).toString().padStart(7, '0');
}

/**
 * The standard date/time specifiers .NET spells with ONE letter, as the culture PATTERNS they
 * actually stand for — `d` is not "a short date" in the abstract, it is this culture's
 * ShortDatePattern. Two patterns joined by a space is how .NET composes `g`/`G`/`f`/`F`.
 */
const DATE_ROLES: Readonly<Record<string, readonly DatePatternName[]>> = {
  d: ['shortDatePattern'],
  D: ['longDatePattern'],
  t: ['shortTimePattern'],
  T: ['longTimePattern'],
  g: ['shortDatePattern', 'shortTimePattern'],
  G: ['shortDatePattern', 'longTimePattern'],
  f: ['longDatePattern', 'shortTimePattern'],
  F: ['longDatePattern', 'longTimePattern'],
  M: ['monthDayPattern'],
  m: ['monthDayPattern'],
  Y: ['yearMonthPattern'],
  y: ['yearMonthPattern'],
};

/**
 * The one-letter specifiers each type takes; any other one letter is .NET's FormatException, which
 * is how a one-letter format is read whatever its letter (`d.ToString("z")` throws). A `DateOnly`
 * takes the date's and a `TimeOnly` the time's (#469), and a `DateTimeOffset` everything but `U`.
 */
const STANDARD_DATE: Readonly<Record<DateType, string>> = {
  dateTime: 'dDfFgGmMoOrRstTuUyY',
  dateOnly: 'dDmMoOrRyY',
  timeOnly: 'tToOrR',
  dateTimeOffset: 'dDfFgGmMoOrRstTuyY',
};

/**
 * What a custom picture of a `DateOnly` or a `TimeOnly` may not name, outside its quotes: a time's
 * parts for the first and a date's for the second, as .NET refuses them. `K` and `g` are taken by
 * a time, which .NET formats as the time on the first day.
 */
const REFUSED_PARTS: Readonly<Partial<Record<DateType, string>>> = {
  dateOnly: ':tfFhHmszK',
  timeOnly: 'dMy/zk',
};

/** The date and time patterns of the culture writing the date, or null when its data did not
 * travel, where `Intl`'s presets stand in. */
function dateTimeFormat(): DateTimeFormatData | null {
  return cultureFormat()?.dateTimeFormat ?? null;
}

/** `Intl`'s presets, for a culture whose patterns did not travel. Close, not exact — which is why
 * the patterns travel at all. */
const DATE_STYLES: Record<string, Intl.DateTimeFormatOptions> = {
  d: { dateStyle: 'short' },
  D: { dateStyle: 'full' },
  t: { timeStyle: 'short' },
  T: { timeStyle: 'medium' },
  g: { dateStyle: 'short', timeStyle: 'short' },
  G: { dateStyle: 'short', timeStyle: 'medium' },
  f: { dateStyle: 'long', timeStyle: 'short' },
  F: { dateStyle: 'full', timeStyle: 'medium' },
  M: { month: 'long', day: 'numeric' },
  m: { month: 'long', day: 'numeric' },
  Y: { year: 'numeric', month: 'long' },
  y: { year: 'numeric', month: 'long' },
};

/** One `Intl` part, for the NAMES a pattern cannot spell — months, weekdays, the AM/PM designator.
 * `Intl` is exactly right about these, in every culture, which is why they are not in the data. With
 * no culture in force the names are the invariant culture's, as the patterns are: the host's own
 * locale wrote `quinta-feira` into an invariant layout on a Portuguese machine. */
function namePart(value: Date, options: Intl.DateTimeFormatOptions, type: string): string {
  const parts = new Intl.DateTimeFormat(activeFormatLocale(), {
    ...options,
    timeZone: 'UTC',
  }).formatToParts(value);
  return parts.find((part) => part.type === type)?.value ?? '';
}

/** What a culture whose data did not travel writes for `/`, `:` and `g`, as `Intl` writes them: the
 * literal between the day and the month of a numeric date, the one after the hour, and the era. */
interface IntlDateSymbols {
  readonly dateSeparator: string;
  readonly timeSeparator: string;
  readonly eraName: string;
}

const dateSymbolsByLocale = new Map<string, IntlDateSymbols>();

function intlDateSymbols(): IntlDateSymbols {
  const locale = activeFormatLocale();
  let found = dateSymbolsByLocale.get(locale);
  if (found === undefined) {
    const sample = new Date(Date.UTC(2026, 8, 24, 10, 30));
    const parts = (options: Intl.DateTimeFormatOptions): Intl.DateTimeFormatPart[] =>
      new Intl.DateTimeFormat(locale, { ...options, timeZone: 'UTC' }).formatToParts(sample);
    const after = (list: Intl.DateTimeFormatPart[], type: string, fallback: string): string => {
      const at = list.findIndex((part) => part.type === type);
      return at >= 0 && list[at + 1]?.type === 'literal' ? list[at + 1].value : fallback;
    };
    const date = parts({ year: 'numeric', month: '2-digit', day: '2-digit' });
    const first = date.find((part) => part.type !== 'literal')?.type ?? 'day';
    found = {
      dateSeparator: after(date, first, '/'),
      timeSeparator: after(parts({ hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }), 'hour', ':'),
      eraName:
        parts({ era: 'short', year: 'numeric' }).find((part) => part.type === 'era')?.value ?? '',
    };
    dateSymbolsByLocale.set(locale, found);
  }
  return found;
}

/** The culture's date separator, time separator and era, from its data or, failing it, `Intl`. */
function dateSymbol(name: keyof IntlDateSymbols): string {
  const data = dateTimeFormat();
  return data !== null ? data[name] : intlDateSymbols()[name];
}

/** How many times the character at `at` repeats from there: the length of the token it starts. */
function runOf(pattern: string, at: number): number {
  let run = 1;
  while (at + run < pattern.length && pattern[at + run] === pattern[at]) run++;
  return run;
}

/** A number written with at least `length` digits, as .NET's `FormatDigits` writes it: two at
 * most unless asked for more. */
function digits(value: number, length: number, unlimited = false): string {
  return String(value).padStart(unlimited ? length : Math.min(length, 2), '0');
}

/** An offset as `z` (`+1`), `zz` (`+01`) and `zzz` (`+01:00`) write it, from its ticks:
 * always signed, its minutes after a colon that is not the culture's time separator. */
function offsetText(ticks: bigint, length: number): string {
  const sign = ticks < 0n ? '-' : '+';
  const minutes = Math.abs(Number(ticks / TICKS_PER_MINUTE));
  const hours = Math.trunc(minutes / 60);
  if (length <= 1) return sign + String(hours);
  const whole = sign + String(hours).padStart(2, '0');
  return length < 3 ? whole : `${whole}:${String(minutes % 60).padStart(2, '0')}`;
}

/** The zone a round trip writes after a clock time, as .NET's `o` and `K` write it: a
 * DateTimeOffset's own offset, `Z` for a UTC time, the offset for a local one, and nothing for a
 * time of no kind (#606). */
function roundTripZone(moment: Clock): string {
  if (moment.type === 'dateTimeOffset' || moment.kind === 'local') return offsetText(moment.offset(), 3);
  return moment.kind === 'utc' ? 'Z' : '';
}

/**
 * Renders a .NET date/time PATTERN as .NET's `FormatCustomized` does, token by token: a run of one
 * letter is one token whose length decides what it writes (`yyyyy` is a five-digit year, `hhh` a
 * two-digit hour, `MMMMM` the month's name), `/` and `:` are the culture's date and time separators
 * (de-DE writes `dd/MM/yyyy` as `24.09.2026`), `z` the offset, a UTC time's zero and any other's
 * own or its zone's, `K` the zone a round trip writes (#606), `g` the era, a quoted run and a
 * `\`-escaped character are text, and `%` makes the character after it a token of its own. They were
 * written as they stand (#470).
 */
function renderPattern(moment: Clock, pattern: string): string {
  const value = moment.date;
  const hours24 = value.getUTCHours();
  const hours12 = hours24 % 12 === 0 ? 12 : hours24 % 12;
  // The culture's names, when its data travelled; `Intl`'s otherwise.
  const names = dateTimeFormat();
  // The year, the month and the day as the culture's calendar counts them, asked only by a part that
  // writes one, as .NET asks its calendar: a time of day alone is written in every calendar (#1191).
  let counted: CalendarDate | null = null;
  const date = (): CalendarDate => (counted ??= calendarDate(moment, calendarOf(names?.calendar)));
  let out = '';

  /** Writes the token a run of `ch` that long, starting at `at`, stands for. */
  const token = (ch: string, run: number, at: number): void => {
    switch (ch) {
      case 'g':
        // The era is the calendar's, which refuses a day it does not write as its year does.
        date();
        out += dateSymbol('eraName');
        return;
      case 'h':
        out += digits(hours12, run);
        return;
      case 'H':
        out += digits(hours24, run);
        return;
      case 'm':
        out += digits(value.getUTCMinutes(), run);
        return;
      case 's':
        out += digits(value.getUTCSeconds(), run);
        return;
      case 'f':
      case 'F': {
        if (run > 7) throw formatError(BAD_DATE_FORMAT);
        const written = sevenDigits(moment).slice(0, run);
        if (ch === 'f') {
          out += written;
          return;
        }
        // `F` drops the zeros that end it, and with them the point in front when nothing is left.
        const kept = written.replace(/0+$/, '');
        if (kept.length > 0) out += kept;
        else if (out.endsWith('.')) out = out.slice(0, -1);
        return;
      }
      case 't': {
        const morning = hours24 < 12;
        const designator =
          names !== null
            ? morning
              ? names.amDesignator
              : names.pmDesignator
            : namePart(value, { hour: 'numeric', hour12: true }, 'dayPeriod');
        out += run === 1 ? designator.slice(0, 1) : designator;
        return;
      }
      case 'd': {
        if (run <= 2) {
          out += digits(date().day, run);
          return;
        }
        const day = value.getUTCDay();
        out +=
          names !== null
            ? (run === 3 ? names.abbreviatedDayNames : names.dayNames)[day]
            : namePart(value, { weekday: run === 3 ? 'short' : 'long' }, 'weekday');
        return;
      }
      case 'M': {
        const month = date().month - 1;
        if (run <= 2) {
          out += digits(month + 1, run);
          return;
        }
        if (names === null) {
          out += namePart(value, { month: run === 3 ? 'short' : 'long' }, 'month');
          return;
        }
        // A month beside its day is named in the genitive where the culture has one, as .NET
        // decides it: a `d` or a `dd` before the month or, failing that, after it.
        const genitive = besideItsDay(pattern, at, run);
        const list =
          run === 3
            ? genitive
              ? names.abbreviatedMonthGenitiveNames
              : names.abbreviatedMonthNames
            : genitive
              ? names.monthGenitiveNames
              : names.monthNames;
        out += list[month];
        return;
      }
      case 'y': {
        const year = date().year;
        out += run <= 2 ? digits(year % 100, run) : digits(year, run, true);
        return;
      }
      case 'z':
        // A UTC time's zero, and any other's offset: a DateTimeOffset's own and the zone's (#606).
        out += offsetText(moment.offset(), run);
        return;
      case 'K':
        out += roundTripZone(moment);
        return;
      case ':':
        out += dateSymbol('timeSeparator');
        return;
      case '/':
        out += dateSymbol('dateSeparator');
        return;
      default:
        out += ch;
    }
  };

  for (let i = 0; i < pattern.length; ) {
    const ch = pattern[i];
    if (ch === "'" || ch === '"') {
      // A quoted run is text, a `\` inside it escaping the next character, as .NET reads it.
      let at = i + 1;
      let closed = false;
      while (at < pattern.length) {
        const inside = pattern[at++];
        if (inside === ch) {
          closed = true;
          break;
        }
        if (inside === '\\') {
          if (at >= pattern.length) throw formatError(BAD_DATE_FORMAT);
          out += pattern[at++];
        } else {
          out += inside;
        }
      }
      if (!closed) throw formatError(`Cannot find a matching quote character for the character '${ch}'.`);
      i = at;
      continue;
    }
    if (ch === '\\') {
      if (i + 1 >= pattern.length) throw formatError(BAD_DATE_FORMAT);
      out += pattern[i + 1];
      i += 2;
      continue;
    }
    if (ch === '%') {
      // The character after it is a token of its own; `%%` and a `%` that ends the picture are refused.
      const next = pattern[i + 1];
      if (next === undefined || next === '%') throw formatError(BAD_DATE_FORMAT);
      token(next, 1, i + 1);
      i += 2;
      continue;
    }
    // `K`, `/`, `:` and a character that is no token stand alone; a token letter takes its run.
    const run = 'ghHmsfFtdMyz'.includes(ch) ? runOf(pattern, i) : 1;
    token(ch, run, i);
    i += run;
  }
  return out;
}

/**
 * The date a moment's day is in `calendar`, or .NET's refusal of a day the calendar does not write, an
 * `ArgumentOutOfRangeException` that names its ticks: ar-SA's Um Al Qura calendar writes from 1900 to
 * 2077, and `DateTime.MinValue.ToString("d")` is refused there.
 */
function calendarDate(moment: Clock, calendar: Calendar): CalendarDate {
  const counted = calendar.dateOf(Number(moment.ticks / TICKS_PER_DAY));
  if (counted !== null) return counted;
  throw exception('System.ArgumentOutOfRangeException', calendar.outOfRange ?? '', {
    paramName: 'time',
    actualValue: moment.ticks,
  });
}

/**
 * Whether a month name at `at`, `run` long, is beside its day, which is when .NET names it in the
 * genitive (`IsUseGenitiveForm`): the nearest `d` before it is a `d` or a `dd`, or else the nearest
 * one after it is. Read over the picture as written, quotes included, as .NET reads it.
 */
function besideItsDay(pattern: string, at: number, run: number): boolean {
  let i = at - 1;
  while (i >= 0 && pattern[i] !== 'd') i--;
  if (i >= 0) {
    let repeat = 0;
    while (--i >= 0 && pattern[i] === 'd') repeat++;
    if (repeat <= 1) return true;
  }
  i = at + run;
  while (i < pattern.length && pattern[i] !== 'd') i++;
  if (i < pattern.length) {
    let repeat = 0;
    while (++i < pattern.length && pattern[i] === 'd') repeat++;
    if (repeat <= 1) return true;
  }
  return false;
}

/** The invariant culture's abbreviated names, which `R` writes whatever culture is reading. */
const INVARIANT_DAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
const INVARIANT_MONTHS = [
  'Jan',
  'Feb',
  'Mar',
  'Apr',
  'May',
  'Jun',
  'Jul',
  'Aug',
  'Sep',
  'Oct',
  'Nov',
  'Dec',
];

/** `yyyy-MM-dd` and `HH:mm:ss` from a date's own parts: no time zone shifts them. */
function sortableParts(value: Date): { date: string; time: string } {
  const two = (part: number): string => String(part).padStart(2, '0');
  return {
    date: `${String(value.getUTCFullYear()).padStart(4, '0')}-${two(value.getUTCMonth() + 1)}-${two(value.getUTCDate())}`,
    time: `${two(value.getUTCHours())}:${two(value.getUTCMinutes())}:${two(value.getUTCSeconds())}`,
  };
}

/**
 * The same moment at UTC, as .NET's ToUniversalTime moves it: a DateTimeOffset's clock less its own
 * offset, a UTC time as it is, and any other less its zone's offset, a time of no kind read as local
 * and a repeated hour as its standard occurrence unless it is marked as its daylight one (#606).
 * Clamped to the calendar, as ToUniversalTime clamps: DateTime.MinValue east of UTC printed year 0000.
 */
function universal(moment: Clock): Clock {
  const moved = moment.ticks - moment.offset();
  const ticks = moved < 0n ? 0n : moved > LAST_TICK ? LAST_TICK : moved;
  return clockOf({ type: moment.type, ticks, kind: 'utc', offset: () => 0n });
}

/**
 * Formats a date through a standard specifier or a custom picture, as .NET formats the type it is
 * (#388, #469). A DateTime's sortable and RFC 1123 forms write its own parts, its round trip ends
 * them with the zone its kind names, and `U` converts to UTC a time that is not UTC already, a time
 * of no kind read as local, as .NET does (#606); a DateTimeOffset's `o` and `K` write its offset, and
 * its `u` and `R` convert it by it. No format is the type's own text: `G` of a
 * DateTime, `d` of a DateOnly, `t` of a TimeOnly, and a DateTimeOffset's `G` with its offset after it.
 */
export function dateText(value: DateToWrite, format: string | null): string {
  const moment = clockOf(value);
  if (format === null) {
    // A clock time on the first day, in a culture whose calendar cannot write the year 1 (fa-IR's,
    // ar-SA's), is written in the invariant sortable form, and a DateTimeOffset's with its offset after
    // it, as .NET writes a time of day held in a DateTime there (#1191).
    if (
      (moment.type === 'dateTime' || moment.type === 'dateTimeOffset') &&
      moment.ticks < TICKS_PER_DAY &&
      calendarOf(dateTimeFormat()?.calendar).timeOfDayInvariant
    ) {
      const { date, time } = sortableParts(moment.date);
      return moment.type === 'dateTime' ? `${date}T${time}` : `${date}T${time} ${offsetText(moment.offset(), 3)}`;
    }
    switch (moment.type) {
      case 'dateOnly':
        return standardDate(moment, 'd');
      case 'timeOnly':
        return standardDate(moment, 't');
      case 'dateTimeOffset': {
        // .NET's DateTimeOffsetPattern: the short date, the long time, and the offset unless the
        // long time already writes one.
        const general = standardDate(moment, 'G');
        const longTime = dateTimeFormat()?.longTimePattern ?? '';
        return /z/.test(longTime.replace(/'[^']*'|"[^"]*"/g, '')) ? general : `${general} ${renderPattern(moment, 'zzz')}`;
      }
      default:
        return standardDate(moment, 'G');
    }
  }
  if (format.length === 1) return standardDate(moment, format);

  // A custom picture — `yyyy-MM-dd HH:mm`, `dd MMM yyyy`, `HH:mm:ss.fff` — drawn token by token as
  // a culture's own patterns are, once its type has been checked to take every part it names.
  const refused = REFUSED_PARTS[moment.type];
  if (refused !== undefined) checkParts(format, refused);
  return renderPattern(moment, format);
}

/** Refuses a picture that names a part its type does not have, outside its quotes and escapes. */
function checkParts(picture: string, refused: string): void {
  for (let i = 0; i < picture.length; i++) {
    const ch = picture[i];
    if (ch === '\\') {
      i++;
    } else if (ch === "'" || ch === '"') {
      const close = picture.indexOf(ch, i + 1);
      if (close < 0) throw formatError(`Cannot find a matching quote character for the character '${ch}'.`);
      i = close;
    } else if (refused.includes(ch)) {
      throw formatError(BAD_DATE_FORMAT);
    }
  }
}

/** A one-letter specifier, which is a STANDARD one whatever its letter: the forms defined to ignore
 * the culture, `U`, and the culture's patterns. A letter the type does not take is .NET's
 * FormatException. */
function standardDate(moment: Clock, letter: string): string {
  if (!STANDARD_DATE[moment.type].includes(letter)) throw formatError(BAD_DATE_FORMAT);
  const value = moment.date;
  // The invariant forms first: they are DEFINED to ignore the culture, which is the whole reason a
  // wire format uses them. They wrote `toISOString()`, which is UTC, so a page off UTC shifted the
  // hour and `o` spelled a `Z` a wall-clock value does not have.
  switch (letter) {
    case 'O':
    case 'o': {
      const { date, time } = sortableParts(value);
      if (moment.type === 'dateOnly') return date;
      if (moment.type === 'timeOnly') return `${time}.${sevenDigits(moment)}`;
      return `${date}T${time}.${sevenDigits(moment)}${roundTripZone(moment)}`;
    }
    case 's': {
      const { date, time } = sortableParts(value);
      return `${date}T${time}`;
    }
    case 'u': {
      const shown = moment.type === 'dateTimeOffset' ? universal(moment).date : value;
      const { date, time } = sortableParts(shown);
      return `${date} ${time}Z`;
    }
    case 'R':
    case 'r': {
      if (moment.type === 'timeOnly') return sortableParts(value).time;
      const shown = moment.type === 'dateTimeOffset' ? universal(moment).date : value;
      const { date, time } = sortableParts(shown);
      const day = `${INVARIANT_DAYS[shown.getUTCDay()]}, ${date.slice(8)} ${INVARIANT_MONTHS[shown.getUTCMonth()]} ${date.slice(0, 4)}`;
      return moment.type === 'dateOnly' ? day : `${day} ${time} GMT`;
    }
    case 'U':
      // The full date and time of the value in UTC, as .NET's ToUniversalTime moves it: a UTC time
      // as it is, and any other by its offset (#606).
      return standardDate(universal(moment), 'F');
  }

  const data = dateTimeFormat();
  const roles = DATE_ROLES[letter];
  if (data !== null) return roles.map((role) => renderPattern(moment, data[role])).join(' ');
  return new Intl.DateTimeFormat(activeFormatLocale(), {
    ...DATE_STYLES[letter],
    timeZone: 'UTC',
  }).format(value);
}
