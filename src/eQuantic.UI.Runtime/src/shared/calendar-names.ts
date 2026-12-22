import { activeFormatData, formatLocale, type DateTimeFormatData } from '../utils/culture';

/**
 * Client twin of the C# `eQuantic.UI.Primitives.CalendarNames` — what a calendar has to say in the
 * reader's language.
 *
 * The SERVER's answer wins: the format culture's own `DateTimeFormatInfo`, which travels with every
 * page (`CultureFormat`, #471) and which the formatter writes a date's names from too, so a calendar
 * and a date never name one month two ways. That is not deference for its own sake: the two sides
 * read different ICU builds and they do not always agree. `ar-EG` abbreviates Sunday as
 * "أحد" in .NET and "الأحد" in a JS runtime's ICU — both correct Arabic, one with the definite
 * article — and the probe found two JS engines disagreeing with each other as well. Deriving
 * independently would put one label in the SSR HTML and a different one in the hydrated tree, and
 * the only symptom would be a flicker on a page nobody debugs in Arabic.
 *
 * `Intl` is the FALLBACK, for a culture whose data did not travel: a switch in the browser while
 * `/_equantic/culture/{name}.json` could not be reached (no network, a server down). A page the
 * server rendered always carries its culture's data, and a page with no culture installed is in the
 * invariant culture, whose data the runtime carries, and never in the host's locale (#471).
 *
 * The fallback answers ONE thing differently, and `calendar-names.spec.ts` pins it: the header's
 * names. The server heads a day's column with CLDR's short width, "Su" and "dom.", from the table the SDK
 * carries, the same on every host (#2032), which `Intl` cannot answer: its
 * `weekday` option has the abbreviated width and the narrow one, and no other. With no data the twin
 * reads the abbreviated width, whole words in pt-PT (#2019).
 *
 * NARROW day names are absent from both sides. CLDR's narrow width is not a name a reader can tell
 * days apart by ("S" is Sunday and Saturday in English), and no shared derivation rescues it: taking
 * the first character of a longer name gives Chinese seven identical headers, because 周日/周一/周二
 * all begin with the same glyph.
 */

/** Where the host cannot say: ISO-8601's answer, and what most locales say. */
const MONDAY = 1;

/** A Sunday, so index 0..6 walks Sunday..Saturday — System.DayOfWeek's own numbering. */
const SUNDAY = Date.UTC(2026, 7, 16);
const DAY = 86_400_000;

function weekdays(style: 'short' | 'long'): string[] {
  const format = new Intl.DateTimeFormat(formatLocale(), { weekday: style, timeZone: 'UTC' });
  return Array.from({ length: 7 }, (_, index) => format.format(new Date(SUNDAY + index * DAY)));
}

/** The Gregorian months' names: a culture whose data did not travel counts the Gregorian calendar
 * (`CultureCalendar`), where `Intl` names the locale's own calendar's months, Dey for January in fa-IR. */
function months(style: 'short' | 'long'): string[] {
  const format = new Intl.DateTimeFormat(formatLocale(), {
    month: style,
    timeZone: 'UTC',
    calendar: 'gregory',
  });
  return Array.from({ length: 12 }, (_, index) =>
    format.format(new Date(Date.UTC(2026, index, 15))),
  );
}

/** The format culture's date data, or null for a culture whose data did not travel. */
function shipped(): DateTimeFormatData | null {
  return activeFormatData()?.dateTimeFormat ?? null;
}

export class CalendarNames {
  /**
   * The day the week starts on, in System.DayOfWeek's numbering (0 = Sunday). `Intl.Locale`
   * counts 1..7 from Monday, so Sunday arrives as 7 and converts to 0. Where the runtime does not
   * carry week data (it is the newest part of Intl), the fallback is Monday — the ISO-8601 default
   * and what the majority of locales answer.
   */
  static get firstDayOfWeek(): number {
    const data = shipped();
    if (data) return data.firstDayOfWeek;
    // `Intl.Locale` is the NEWEST part of Intl and week data is newer still: a minimal build (or
    // an older browser) may have neither, and constructing it blind would throw where the whole
    // point of this branch is to answer without a server.
    if (typeof Intl.Locale !== 'function') return MONDAY;
    try {
      // The culture installed with no data: a page with none installed is the invariant culture,
      // whose data the runtime carries, so a culture is always named here.
      const locale = new Intl.Locale(formatLocale() ?? 'en-US') as Intl.Locale & {
        weekInfo?: { firstDay: number };
        getWeekInfo?: () => { firstDay: number };
      };
      const info = locale.getWeekInfo?.() ?? locale.weekInfo;
      // Intl counts 1..7 from Monday; System.DayOfWeek counts 0..6 from Sunday.
      return info ? (info.firstDay === 7 ? 0 : info.firstDay) : MONDAY;
    } catch {
      return MONDAY;
    }
  }

  /**
   * The seven day names in their short form, what heads a day's column, ALWAYS Sunday-first: the
   * calendar rotates them itself. The server's short names (CLDR's, from the SDK's table), verbatim; with no data, `Intl`'s
   * abbreviated width, the nearest it has (see the module's note).
   */
  static get dayNamesShort(): string[] {
    return shipped()?.shortestDayNames ?? weekdays('short');
  }

  /** The seven day names in full, Sunday-first — what a cell announces to a screen reader. */
  static get dayNamesLong(): string[] {
    return shipped()?.dayNames ?? weekdays('long');
  }

  /** The twelve month names in full, January-first. */
  static get monthNames(): string[] {
    return shipped()?.monthNames ?? months('long');
  }

  /** The twelve month names abbreviated, January-first. */
  static get monthNamesShort(): string[] {
    return shipped()?.abbreviatedMonthNames ?? months('short');
  }

  /**
   * The culture's short date pattern, as .NET writes it — the same string the parser reads, so a
   * hint derived from it can never ask for an order the parser refuses.
   */
  static get shortDatePattern(): string {
    return shipped()?.shortDatePattern ?? INVARIANT_SHORT_DATE;
  }
}

/** What .NET's invariant culture answers, for a culture whose data did not travel. */
const INVARIANT_SHORT_DATE = 'MM/dd/yyyy';
