import { describe, it, expect } from 'vitest';
import { materializeTheme, type ThemeData } from './theme-bridge';
import { photonTheme } from './design-system.generated';
import type { SizeVariantValue } from './enums.generated';
import * as valueTypes from './value-types';
import * as themeSlots from './theme-slots';
import * as vocabulary from './vocabulary';
import { ColorToken, FontFile, Point, ThemeValues, TypeScaling, TypeStop, TypeStyle, type AppTheme } from './value-types';
import type { HydratableConstructor } from '../utils/hydrate';
import * as interfaceDefaults from './interface-defaults';
import { ReferenceTones } from './reference-tones';
import { AppThemeExtensions, ButtonTheme, MarkdownTheme, NavigationTheme, slotType } from './theme-slots';
import { SheetTheme } from './sheet-theme';
import { SheetPalette } from './components/SheetPalette';
// The SAME fixture the C# ThemeBridgeTests pins (ThemeBridge.SerializeJson(PhotonTheme.Instance)).
// Round-tripping it back to the generated photonTheme proves the C# serializer and the TS materializer
// agree byte-for-byte — the guarantee that a client hydrates the exact theme the server rendered.
import photonData from './theme-bridge.photon.json';
// What C#'s ThemeBridgeTests writes for a theme that carries two records: the bridge's `values`, the `$hydration` eqc
// writes into each record's twin, and what .NET holds in each member, written from the records and not the JSON.
import valuesFixture from './theme-values.fixture.json';
// What C# resolves for a theme whose Button slot names a role, a role at an opacity over another and a literal: the theme as
// the server writes it, and the colours each look comes to (PartStyleFixtureTests).
import partStyleFixture from './part-style.fixture.json';
import type { BoxStyle, SolidBrush } from './vocabulary';

describe('theme bridge: materializeTheme ∘ ThemeBridge.SerializeJson === photonTheme', () => {
  const data = photonData as unknown as ThemeData;
  const theme = materializeTheme(data);
  const asRecord = photonTheme as unknown as Record<string, unknown>;

  it('round-trips every surface/chrome token', () => {
    for (const key of Object.keys(data.surfaces)) {
      expect((theme as unknown as Record<string, unknown>)[key]).toEqual(asRecord[key]);
    }
    expect(theme.disabledOpacity).toBe(photonTheme.disabledOpacity);
  });

  it('round-trips every variant color group', () => {
    for (const variant of Object.keys(data.variants)) {
      expect(theme.colors(variant)).toEqual(photonTheme.colors(variant));
    }
  });

  it('round-trips the type scale', () => {
    for (const role of Object.keys(data.type)) {
      expect(theme.type(role)).toEqual(photonTheme.type(role));
    }
  });

  it('round-trips elevations 0..5', () => {
    for (let level = 0; level <= 5; level++) {
      expect(theme.elevation(level)).toEqual(photonTheme.elevation(level));
    }
  });

  // A SizeStyles crosses member by member, and the browser reads the look of each size as C# states it (#2570).
  it('reads the look of each size from the theme it was sent', () => {
    const sizes: SizeVariantValue[] = ['xSmall', 'small', 'medium', 'large', 'xLarge'];

    for (const size of sizes) {
      expect(theme.controls?.container?.of(size)).toEqual(photonTheme.controls!.container!.of(size));
      expect(theme.controls?.compactContainer?.of(size)).toEqual(
        photonTheme.controls!.compactContainer!.of(size),
      );
    }
    expect(theme.controls?.container?.of('xSmall').type?.size).toBe(12);
    expect(theme.controls?.container?.of('xLarge').iconSize).toBe(24);
  });

  it('round-trips the shape scale', () => {
    for (const scale of Object.keys(data.shape)) {
      expect(theme.shape(scale)).toBe(photonTheme.shape(scale));
    }
  });

  it('preserves the generator fallbacks (unknown variant → primary, unknown role → bodyL)', () => {
    expect(theme.colors('nope')).toEqual(theme.colors('primary'));
    expect(theme.type('nope')).toEqual(theme.type('bodyL'));
    expect(theme.shape('nope')).toBe(theme.shape('medium'));
  });
});

describe('theme bridge: a distinct theme materializes to distinct values', () => {
  it('a Material-like blob yields the M3 primary, not Photon blue', () => {
    // A hand-built blob standing in for MaterialTheme.Instance's primary (#6750A4). Only the shape of
    // the wire matters here; the C#↔TS value agreement is covered by the fixture round-trip above.
    const purple: [number, number, number, number] = [103, 80, 164, 255];
    const white: [number, number, number, number] = [255, 255, 255, 255];
    const material = materializeTheme({
      ...(photonData as unknown as ThemeData),
      variants: {
        ...(photonData as unknown as ThemeData).variants,
        primary: [
          [purple, purple],
          [white, white],
          [purple, purple],
          [purple, purple],
          [white, white],
        ],
      },
    });

    expect(material.colors('primary').base.light).toEqual({ r: 103, g: 80, b: 164, a: 255 });
    expect(material.colors('primary').base.light).not.toEqual(
      photonTheme.colors('primary').base.light,
    );
  });

  // The theme's CODE FACE, which a component may read as `context.Theme.MonoFamily`. It is the half
  // the C# side shipped first: `family` on a role crossed in the same slice, and the wire tuple
  // stopped one field short, so the client re-rendered the system font over the server's brand.
  it('carries a role whose size follows the window, as the C# ThemeBridge writes it', () => {
    const base = photonData as unknown as ThemeData;
    const fluid = materializeTheme({
      ...base,
      type: { ...base.type, display: [54, 67.5, 'bold', 0, [1, 1.3], false, false, null, [34, 4.2, 54]] },
    } as ThemeData);
    expect(fluid.type('display').fluid?.at(1000)).toBe(42);
    expect(fluid.type('display').family).toBeUndefined();
    expect(materializeTheme(base).type('display').fluid).toBeNull();
  });

  it("answers Code from the theme's own palette, which crosses with the rest (#936)", () => {
    const data = photonData as unknown as ThemeData;
    const ink = data.surfaces.background;
    const themed = materializeTheme({ ...data, code: { ...data.code, keyword: ink } } as unknown as ThemeData);

    expect(themed.code('keyword')).toEqual(materializeTheme(data).background);
    expect(Object.keys(data.code ?? {})).toContain('keyword');
    for (const kind of Object.keys(data.code ?? {}))
      expect(materializeTheme(data).code(kind)).toEqual(photonTheme.code(kind));
  });

  it("carries the theme's code face, and omits it when there is none", () => {
    const base = photonData as unknown as ThemeData;
    const branded = materializeTheme({ ...base, monoFamily: 'JetBrains Mono' } as ThemeData);
    expect(branded.monoFamily?.name).toBe('JetBrains Mono');

    // Photon names none, so the payload has no such key and the client must answer undefined
    // rather than an empty string — the shape `WithThemeFace` tests for on the other side.
    expect(materializeTheme(base).monoFamily).toBeUndefined();
  });

  it("carries the sheet's slot with the members it names, and none for a theme that names none", () => {
    const data = photonData as unknown as ThemeData;
    // Photon names no sheet colour, so its theme has no slot, as C# `PhotonTheme.Instance.Sheet` is null: the tones a
    // formula's references are drawn in are derived in the browser from its series (#989).
    const photon = materializeTheme(data);
    expect(data.sheet).toBeUndefined();
    expect(photon.sheet ?? null).toBeNull();
    expect(photonTheme.sheet ?? null).toBeNull();
    const gridline = [
      [18, 52, 86, 1],
      [101, 67, 33, 1],
    ] as const;
    const slotted = materializeTheme({ ...data, sheet: { gridline } } as unknown as ThemeData);
    expect(slotted.sheet!.gridline!.light).toEqual({ r: 18, g: 52, b: 86, a: 1 });
    expect(slotted.sheet!.headerText).toBeNull();
    expect(slotted.sheet!.references).toBeNull();
  });

  it("keeps the More legs of the slot's colours, and derives the tones' More legs against the cell's own (#989)", () => {
    // A cell that steps up at More to a dark surface: the tones' More legs are derived against it, as C# derives them on
    // Photon (`ReferenceTones.Derive` over the token's four legs), not against the cell's light and dark.
    const cell = [
      [255, 255, 255, 255],
      [20, 24, 30, 255],
      [32, 32, 32, 255],
      [8, 8, 8, 255],
    ] as const;
    const legs = cell.map(([r, g, b, a]) => ({ r, g, b, a }));
    const slotted = materializeTheme({ ...photonData, sheet: { cellBackground: cell } } as unknown as ThemeData);

    const held = slotted.sheet!.cellBackground!;
    expect([held.light, held.dark, held.moreLight, held.moreDark]).toEqual(legs);
    const whole = (t: ColorToken) => [t.light, t.dark, t.moreLight, t.moreDark];
    const against = ReferenceTones.derive(photonTheme.data.series, new ColorToken(legs[0], legs[1], legs[2], legs[3]));
    const asLight = ReferenceTones.derive(photonTheme.data.series, new ColorToken(legs[0], legs[1]));
    expect(SheetTheme.referencesOf(slotted).map(whole)).toEqual(against.map(whole));
    expect(against.map(whole), 'the More legs of the answer depend on the surface they are derived against').not.toEqual(
      asLight.map(whole),
    );
  });

  it('reads every sheet colour as its default for a theme that names no slot', () => {
    const theme = materializeTheme(photonData as unknown as ThemeData);
    const palette = SheetPalette.of(theme);
    expect(palette.gridline).toEqual(theme.border);
    expect(palette.headerBackground).toEqual(theme.surfaceSubtle);
    expect(palette.cellBackground).toEqual(theme.surface);
    expect(palette.cellText).toEqual(theme.textPrimary);
    expect(palette.activeOutline).toEqual(theme.focusRing);
    expect(palette.references).toEqual(SheetTheme.referencesOf(theme));
  });

  it("derives the tones of Photon's yellow, light leg #a16c00, and takes the ones a theme's slot names", () => {
    const theme = materializeTheme(photonData as unknown as ThemeData);
    expect(SheetTheme.referencesOf(theme)[3].light).toEqual({ r: 0xa1, g: 0x6c, b: 0x00, a: 255 });
    expect(SheetTheme.referencesOf(theme)[3].dark).toEqual({ r: 0xc9, g: 0x85, b: 0x00, a: 255 });
    // The slot's own list is taken as it is, as C# `SheetTheme.ReferencesOf` takes it.
    const named = [
      [
        [1, 2, 3, 255],
        [4, 5, 6, 255],
      ],
    ];
    const slotted = materializeTheme({ ...photonData, sheet: { references: named } } as unknown as ThemeData);
    expect(SheetTheme.referencesOf(slotted)).toHaveLength(1);
    expect(SheetTheme.referencesOf(slotted)[0].dark).toEqual({ r: 4, g: 5, b: 6, a: 255 });
  });

  // The document's two members a theme need not answer (#1038): the text face beside the code face,
  // and the selected text's colour. The four colours every theme has ride the surfaces above.
  it("carries the theme's text face and its selected text's colour, and omits them when there are none", () => {
    const base = photonData as unknown as ThemeData;
    const white: [number, number, number, number] = [255, 255, 255, 255];
    const branded = materializeTheme({
      ...base,
      textFamily: 'Atkinson Hyperlegible Next',
      onSelection: [white, white],
    } as ThemeData);
    expect(branded.textFamily?.name).toBe('Atkinson Hyperlegible Next');
    expect(branded.onSelection?.light).toEqual({ r: 255, g: 255, b: 255, a: 255 });

    const plain = materializeTheme(base);
    expect(plain.textFamily).toBeUndefined();
    expect(plain.onSelection).toBeUndefined();
    expect(plain.selection).toEqual(photonTheme.selection);
  });

  // A family the theme ships crosses with its files (Copilot's third review of #1062): rebuilt from
  // its name alone, a component read two files on the server and none after hydration.
  it('rebuilds a shipped family with its files, for the text and code faces and for a role', () => {
    const base = photonData as unknown as ThemeData;
    const brand = [
      'Brand Sans',
      ['Acme.App', 'eQuantic.UI.Fonts/Brand.ttf', 200, 800, false],
      ['Acme.App', 'eQuantic.UI.Fonts/Brand-Italic.ttf', 200, 800, true],
    ] as const;
    const heading = base.type['heading'];
    const shipped = materializeTheme({
      ...base,
      textFamily: brand,
      monoFamily: ['Brand Mono', ['Acme.App', 'eQuantic.UI.Fonts/BrandMono.ttf', 400, 400, false]],
      type: { ...base.type, heading: [...heading.slice(0, 5), false, false, brand] },
    } as unknown as ThemeData);

    for (const family of [shipped.textFamily!, shipped.type('heading').family!]) {
      expect(family.name).toBe('Brand Sans');
      expect(family.files).toEqual([
        new FontFile('Acme.App', 'eQuantic.UI.Fonts/Brand.ttf', 200, 800, false),
        new FontFile('Acme.App', 'eQuantic.UI.Fonts/Brand-Italic.ttf', 200, 800, true),
      ]);
      expect(family.files[1]).toBeInstanceOf(FontFile);
    }
    expect(shipped.monoFamily!.files).toEqual([new FontFile('Acme.App', 'eQuantic.UI.Fonts/BrandMono.ttf', 400, 400, false)]);
    expect(materializeTheme({ ...base, textFamily: 'Georgia' } as ThemeData).textFamily!.files).toEqual([]);
  });

  it('materializeTheme returns a structurally valid AppTheme', () => {
    const t: AppTheme = materializeTheme(photonData as unknown as ThemeData);
    expect(typeof t.colors).toBe('function');
    expect(typeof t.type).toBe('function');
    expect(typeof t.elevation).toBe('function');
    expect(typeof t.shape).toBe('function');
    expect(t.surface.light).toBeDefined();
  });
});

describe('theme bridge: the slots and the code palette cross (E6a, #1241; #936)', () => {
  const theme = materializeTheme(photonData as unknown as ThemeData);

  it('carries the control ladder and the Button slot as the generated Photon theme holds them', () => {
    expect(theme.controls).toEqual(photonTheme.controls);
    // Photon's Button slot IS its record's default (C# `ButtonTheme.Default`): the server writes the marker, not the
    // members, and the browser answers the default it holds once, as the generated Photon theme does.
    expect(theme.button).toBe(ButtonTheme.default);
    expect(photonTheme.button).toBe(ButtonTheme.default);
    expect(ButtonTheme.default.minWidth).toBe(64);
    expect(theme.controls?.height?.compact?.medium).toBe(32);
  });

  it('answers code(kind) from the palette the server wrote', () => {
    const custom = materializeTheme({
      ...(photonData as unknown as ThemeData),
      code: { keyword: [[1, 2, 3, 255], [4, 5, 6, 255]] },
    });
    expect(custom.code('keyword').light).toEqual({ r: 1, g: 2, b: 3, a: 255 });
    // A kind the payload does not carry derives as before.
    expect(custom.code('comment')).toEqual(photonTheme.code('comment'));
  });

  it('leaves a slot the theme does not answer null', () => {
    const bare = materializeTheme({ ...(photonData as unknown as ThemeData), controls: undefined, button: undefined });
    expect(bare.controls).toBeNull();
    expect(bare.button).toBeNull();
  });
});

describe('theme bridge: the form control slots cross (E6b, #1242)', () => {
  const theme = materializeTheme(photonData as unknown as ThemeData);

  it('carries the five slots as the generated Photon theme holds them', () => {
    expect(theme.iconButton).toEqual(photonTheme.iconButton);
    expect(theme.input).toEqual(photonTheme.input);
    expect(theme.selectionControls).toEqual(photonTheme.selectionControls);
    expect(theme.segmented).toEqual(photonTheme.segmented);
    expect(theme.chip).toEqual(photonTheme.chip);
  });

  it('carries each kind of member: a number, a ladder, a value by density, a colour and an enum', () => {
    expect(theme.chip?.paddingX).toBe(12);
    expect(theme.iconButton?.iconSize?.small).toBe(16);
    expect(theme.selectionControls?.box?.compact).toBe(20);
    expect(theme.input?.labelRole).toBe('label');
    expect(theme.chip?.labelWeight).toBe('semiBold');
  });

  // Photon leaves a colour that is one of its roles null, so the control reads the role itself and a
  // theme that changes the role recolours it; a colour crosses when a theme names one of its own.
  it('carries a colour a theme names in a slot, and leaves a role Photon reads itself null', () => {
    expect(theme.input?.borderColor).toBeNull();
    const green: [number[], number[]] = [
      [0, 128, 0, 255],
      [0, 160, 0, 255],
    ];
    const custom = materializeTheme({
      ...(photonData as unknown as ThemeData),
      input: { borderColor: green },
    } as unknown as ThemeData);
    expect(custom.input?.borderColor?.light).toEqual({ r: 0, g: 128, b: 0, a: 255 });
    expect(custom.input?.borderColor?.dark).toEqual({ r: 0, g: 160, b: 0, a: 255 });
  });

  it("answers a member the server's theme names, and leaves a slot it does not answer null", () => {
    const custom = materializeTheme({ ...(photonData as unknown as ThemeData), chip: { paddingX: 20 }, input: undefined });
    expect(custom.chip?.paddingX).toBe(20);
    expect(custom.chip?.gap).toBeNull();
    expect(custom.input).toBeNull();
  });
});

describe('theme bridge: the navigation and collection slots and the document\'s cross (E6d, #1244)', () => {
  const theme = materializeTheme(photonData as unknown as ThemeData);
  const families = ['navigation', 'list', 'table', 'badge', 'calendar', 'markdown'] as const;

  it('materializes each family as the generated Photon theme holds it', () => {
    for (const family of families) expect(theme[family], family).toEqual(photonTheme[family]);
  });

  it('reads every member the server wrote, each in its kind', () => {
    for (const family of families) {
      const written = (photonData as unknown as Record<string, Record<string, unknown>>)[family];
      const read = theme[family] as unknown as Record<string, unknown>;
      for (const name of Object.keys(written)) {
        expect(name in read, `${family}.${name} is declared by its mirror`).toBe(true);
        expect(read[name], `${family}.${name}`).not.toBeNull();
      }
    }
    expect(theme.navigation?.tabHeight).toBe(48);
    // A colour that is one of Photon's roles stays null, so the component reads the role itself.
    expect(theme.navigation?.inactiveColor).toBeNull();
    expect(theme.badge?.avatarSize?.xLarge).toBe(56);
    expect(theme.calendar?.titleRole).toBe('titleSmall');
    expect(theme.table?.headerUppercase).toBe(true);
  });

  it('skips a member the mirror does not declare, and keeps the rest', () => {
    const newer = materializeTheme({
      ...(photonData as unknown as ThemeData),
      list: { itemHeight: 60, rowSpacing: 4 },
    });
    expect(newer.list?.itemHeight).toBe(60);
    expect('rowSpacing' in (newer.list as object)).toBe(false);
  });

  it('With lays each of the six slots it is given over the theme and forwards the rest', () => {
    const navigation = new NavigationTheme({ tabHeight: 60 });
    const markdown = new MarkdownTheme({ blockGap: 30 });
    const replaced = AppThemeExtensions.with(
      theme, null, null, null, null, null, null, null, null, null, null, null, null, navigation, null, null, null,
      null, markdown,
    );
    expect(replaced.navigation?.tabHeight).toBe(60);
    expect(replaced.navigation?.barHeight).toBe(theme.navigation?.barHeight);
    expect(replaced.markdown?.blockGap).toBe(30);
    expect(replaced.markdown?.heading1).toBe(theme.markdown?.heading1);
    for (const family of ['list', 'table', 'badge', 'calendar'] as const) {
      expect(replaced[family], family).toBe(theme[family]);
    }
    expect(replaced.button).toBe(theme.button);
    expect(replaced.colors('primary')).toEqual(theme.colors('primary'));
  });
});

// ---- a theme's own values (#2464) ----------------------------------------------------------------

interface TwinEntry {
  name: string;
  hydration: string;
  runtime: string[];
}

/**
 * The twin eqc writes for a record, by hand: a class of the record's name whose `$hydration` is the map C#'s
 * `HydrationSpec.Members` wrote into the fixture, its names bound to the runtime's own twins. eqc's lowering of the
 * read (group 3 of the change) is not exercised here: the read is called as eqc will call it, with the twin passed.
 */
function twinOf(entry: TwinEntry): HydratableConstructor {
  const exports = { ...vocabulary, ...valueTypes, ...themeSlots } as unknown as Record<string, unknown>;
  for (const name of entry.runtime) expect(exports[name], `the runtime exports no ${name}`).toBeDefined();
  const spec = new Function(...entry.runtime, `return (${entry.hydration});`)(...entry.runtime.map((name) => exports[name]));
  const holder = { [entry.name]: class { static get $hydration() { return spec; } } };
  return holder[entry.name] as unknown as HydratableConstructor;
}

describe("theme bridge: a theme's own values revive to their twins", () => {
  const fixture = valuesFixture as unknown as {
    values: Record<string, unknown>;
    twins: Record<string, TwinEntry>;
    expected: {
      forest: Record<string, unknown>;
      paper: Record<string, unknown>;
      lead: { size: number; lineHeight: number; italic: boolean; family: string; files: string[]; fluid: number[] };
      caption: [number, number, number][];
      motto: string;
    };
    slot: { lead: unknown };
  };
  const [inksName, typeName] = Object.keys(fixture.values);
  const Inks = twinOf(fixture.twins[inksName]);
  const Type = twinOf(fixture.twins[typeName]);
  const cura = (): AppTheme => materializeTheme({ ...(photonData as unknown as ThemeData), values: fixture.values });

  const files = (style: TypeStyle) =>
    style.family!.files.map((file) => [file.assembly, file.resource, file.minWeight, file.maxWeight, file.italic ? 'True' : 'False'].join('/'));
  // The wire holds the shortest text that names a single, and a style holds the single: a record's floats hydrate to it
  // ('single'), and the constructor a role's and a slot's tuple go through rounds to it, as C#'s does.
  const single = Math.fround;
  const expectLead = (lead: TypeStyle) => {
    const expected = fixture.expected.lead;
    expect(lead).toBeInstanceOf(TypeStyle);
    expect(lead.size).toBe(single(expected.size));
    expect(lead.lineHeight).toBe(single(expected.lineHeight));
    expect(lead.italic).toBe(true);
    expect(lead.family?.name).toBe(expected.family);
    expect(files(lead)).toEqual(expected.files);
    expect(lead.fluid ? [lead.fluid.min, lead.fluid.percentOfWindow, lead.fluid.max] : null).toEqual(expected.fluid.map(single));
  };

  it('a record revives to its twin, its colours as tokens that answer every member as .NET does', () => {
    const inks = AppThemeExtensions.value(cura(), inksName, Inks) as { forest: ColorToken; paper: ColorToken };
    const answers = (token: ColorToken) => ({
      light: token.light,
      dark: token.dark,
      moreLight: token.moreLight,
      moreDark: token.moreDark,
      differsAtMore: token.differsAtMore,
    });

    expect(inks).toBeInstanceOf(Inks as unknown as new () => object);
    expect(inks.forest).toBeInstanceOf(ColorToken);
    expect(answers(inks.forest)).toEqual(fixture.expected.forest);
    // A token with no More pair answers its Standard legs at More and does not step up, as the twin built in the
    // browser does: one that stepped up would have the web write a contrast switch the server did not.
    expect(inks.paper).toBeInstanceOf(ColorToken);
    expect(answers(inks.paper)).toEqual(fixture.expected.paper);
    expect(inks.paper.differsAtMore).toBe(false);
    expect(inks.paper).toEqual(new ColorToken(inks.paper.light, inks.paper.dark));
  });

  // A token whose More legs differ in one mode only steps up at More, as C#'s DiffersAtMore answers: the server writes
  // its More legs, the unchanged one equal to its Standard leg, and the twin drops that one as unstated. Read as both
  // legs stated, the token stepped up in neither case, and the web wrote no contrast switch the server wrote.
  it('a token that steps up at More in one mode only steps up, its unchanged leg its Standard one', () => {
    type Legs = { light: unknown; dark: unknown; moreLight: unknown; moreDark: unknown };
    const inks = fixture.values[inksName] as { forest: Legs };
    const { light, dark, moreLight, moreDark } = inks.forest;
    const cases: [string, Legs][] = [
      ['the light leg only', { light, dark, moreLight, moreDark: dark }],
      ['the dark leg only', { light, dark, moreLight: light, moreDark }],
    ];
    for (const [steps, forest] of cases) {
      const theme = materializeTheme({
        ...(photonData as unknown as ThemeData),
        values: { ...fixture.values, [inksName]: { ...inks, forest } },
      });
      const token = (AppThemeExtensions.value(theme, inksName, Inks) as { forest: ColorToken })
        .forest;

      expect(token.differsAtMore, steps).toBe(true);
      expect([token.moreLight, token.moreDark], steps).toEqual([forest.moreLight, forest.moreDark]);
      expect(token.toJSON(), `${steps}: it crosses back as the server wrote it`).toEqual(forest);
    }
  });

  it('a type style revives with its face, its files, its slant and its fluid size', () => {
    const type = AppThemeExtensions.value(cura(), typeName, Type) as { lead: TypeStyle; motto: string };

    expectLead(type.lead);
    expect(type.motto).toBe(fixture.expected.motto);
  });

  // The browser compares a stop's factor with the one it computes, and the style's own size with its table's stop at 1: a
  // stop that crossed as the doubles of the wire's text equals neither, and the scaling no longer equals the one it is.
  it('a type style that grows by a table revives with every number of it the single .NET holds', () => {
    const { caption } = AppThemeExtensions.value(cura(), typeName, Type) as { caption: TypeStyle };
    const built = TypeScaling.stops(fixture.expected.caption.map(([scale, size, lineHeight]) => new TypeStop(scale, size, lineHeight)));

    expect(caption.scaling.table).toHaveLength(3);
    for (const [i, stop] of caption.scaling.table!.entries()) {
      expect(stop).toBeInstanceOf(TypeStop);
      expect([stop.scale, stop.size, stop.lineHeight]).toEqual(fixture.expected.caption[i].map(single));
    }
    expect(caption.scaling.equals(built)).toBe(true);
    expect(built.equals(caption.scaling)).toBe(true);
    expect(() => caption.withSize(17.2)).not.toThrow();
  });

  it("a slot's type style is read as a role's, the tail included", () => {
    expectLead(slotType(fixture.slot.lead)!);
  });

  it('a second read answers the same instance, and Get answers what Value does', () => {
    const theme = cura();
    const first = AppThemeExtensions.value(theme, inksName, Inks);

    expect(AppThemeExtensions.value(theme, inksName, Inks)).toBe(first);
    expect(theme.values.get(inksName, Inks)).toBe(first);
  });

  it('a record a subtree lays over the theme is read in its place, and every other is the theme\'s', () => {
    const theme = cura();
    const appType = AppThemeExtensions.value(theme, typeName, Type);
    const section = Object.assign(Object.create((Inks as unknown as { prototype: object }).prototype) as object, { forest: null });

    const laid = AppThemeExtensions.with(
      theme, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null,
      null, null, null, [section],
    );

    expect(AppThemeExtensions.value(laid, inksName, Inks)).toBe(section);
    expect(AppThemeExtensions.value(laid, typeName, Type)).toBe(appType);
    expect(laid.values).toBe(laid.values);
    expect((AppThemeExtensions.value(theme, inksName, Inks) as object)).not.toBe(section);
  });

  it('a theme without the record throws C#\'s message, and Get answers null', () => {
    class Unknown {}
    const read = () => AppThemeExtensions.value(photonTheme, 'Cura.Unknown', Unknown as unknown as HydratableConstructor);

    expect(read).toThrow("carries no Unknown. Add the record to the theme's Values, or choose the theme that carries it.");
    expect(photonTheme.values.get('Cura.Unknown', Unknown as unknown as HydratableConstructor)).toBeNull();
  });
});

describe("theme bridge: a theme's value of a value type is refused by its C# name", () => {
  it('names a vocabulary struct whose class a bundle renamed', () => {
    const { name } = Point;
    Object.defineProperty(Point, 'name', { value: 'q', configurable: true });
    try {
      expect(() => ThemeValues.of([new Point(1, 2)])).toThrow('and Point is a value type');
    } finally {
      Object.defineProperty(Point, 'name', { value: name, configurable: true });
    }
  });
});

describe("theme bridge: a theme with no values of its own answers ThemeValues.none", () => {
  // #2467's review found a default of IAppTheme whose twin read the theme's own member and recursed forever, and a
  // theme on which the member was undefined. Each producer of a theme is held here, read as eqc's twin reads it.
  it('the default theme, the one rebuilt from JSON that sends none, and an override of either', () => {
    const fromJson = materializeTheme(photonData as unknown as ThemeData);

    expect(photonTheme.values).toBe(ThemeValues.none);
    expect(fromJson.values).toBe(ThemeValues.none);
    expect(AppThemeExtensions.with(photonTheme).values).toBe(ThemeValues.none);
    expect(AppThemeExtensions.with(fromJson, null, new ButtonTheme({ minWidth: 88 })).values).toBe(ThemeValues.none);
  });

  it("an app's theme that relies on the default delegates to it, and the default reads nothing of the theme", () => {
    // eqc writes `get values() { return IAppTheme.values(this); }` into the twin of a theme that declares none (#414).
    const twin = {
      get values(): ThemeValues {
        return interfaceDefaults.IAppTheme.values(this as unknown as AppTheme);
      },
    };

    expect(twin.values).toBe(ThemeValues.none);
  });
});

describe('theme bridge: a part look crosses, and the browser resolves it as the server does (#2568)', () => {
  const theme = materializeTheme(partStyleFixture.theme as unknown as ThemeData);
  const legs = (token: ColorToken | null | undefined) =>
    token
      ? [token.light, token.dark, token.moreLight, token.moreDark, token.mediumLight, token.mediumDark].map(leg => [leg.r, leg.g, leg.b, leg.a])
      : null;

  const solid = (fill: unknown): ColorToken | null => (fill == null ? null : (fill as SolidBrush).color);

  it('reads the recipe the server wrote: a role, a role at an opacity over another, and a literal', () => {
    const primary = theme.button!.container!.of('primary');
    expect(primary.background?.colors[0].role).toBe('base');
    expect(primary.border?.start.color.role).toBe('borderStrong');
    expect(primary.border?.start.color.opacity).toBeCloseTo(0.5, 6);
    expect(primary.foreground?.token).toEqual(new ColorToken({ r: 0x12, g: 0xab, b: 0x34, a: 255 }, { r: 0x56, g: 0xcd, b: 0x78, a: 255 }));
    expect(primary.hover?.background?.colors[0].role).toBe('onBase');
    expect(primary.hover?.background?.colors[0].under?.role).toBe('base');
    expect(primary.pressed?.background?.colors[0].opacity).toBe(Math.fround(1 / 3));
    expect(primary.disabled?.foreground?.role).toBe('onBase');
    expect(primary.disabled?.foreground?.roleVariant).toBe('info');
    expect(primary.disabled?.foreground?.opacity).toBeCloseTo(0.38, 6);
  });

  it('resolves each look to the colours C# resolves, rest and disabled, for the variant it is drawn in', () => {
    expect(partStyleFixture.cases).toHaveLength(4);
    for (const c of partStyleFixture.cases) {
      const variant = c.variant as 'primary' | 'destructive';
      const look = theme.button!.container!.of(variant);
      const box = look.applyTo({}, theme, variant, c.disabled) as BoxStyle;
      const where = `${c.variant}${c.disabled ? ' disabled' : ''}`;
      expect(legs(solid(box.background)), `${where}: background`).toEqual(c.background);
      expect(legs(box.foreground as ColorToken | null), `${where}: foreground`).toEqual(c.foreground);
      expect(legs(box.border.isNone ? null : box.border.start.color), `${where}: border colour`).toEqual(c.borderColor);
      expect(legs(solid(box.hover?.background)), `${where}: hover`).toEqual(c.hoverBackground);
      expect(legs(solid(box.pressed?.background)), `${where}: pressed`).toEqual(c.pressedBackground);
    }
  });

  it('draws the SDK\'s own button from the roles of the theme it is drawn under, and a role the theme recolours follows', () => {
    const green = new ColorToken({ r: 0x12, g: 0xab, b: 0x34, a: 255 });
    const recoloured = { ...theme, borderStrong: green } as AppTheme;
    const outline = ButtonTheme.default.container!.of('outline');
    expect((outline.applyTo({}, recoloured, 'outline') as BoxStyle).border.start.color).toBe(green);
    expect((outline.applyTo({}, theme, 'outline') as BoxStyle).border.start.color).toBe(theme.borderStrong);
  });
});

describe("theme bridge: a part look in a theme's own record revives with its colours (#2568)", () => {
  const fixture = valuesFixture as unknown as {
    looks: {
      values: Record<string, unknown>;
      twin: TwinEntry;
      expected: {
        foregroundToken: { light: { r: number; g: number; b: number; a: number } };
        foregroundUnder: string;
        hoverRole: string;
        hoverOpacity: number;
        hoverUnder: string;
        pressedOpacity: number;
        hoverResolved: number[][];
        foregroundResolved: number[][];
      };
    };
  };
  const { looks } = fixture;
  const [name] = Object.keys(looks.values);
  const Looks = twinOf(looks.twin);
  const theme = (): AppTheme => materializeTheme({ ...(photonData as unknown as ThemeData), values: looks.values });
  const legs = (token: ColorToken | null | undefined) =>
    token
      ? [token.light, token.dark, token.moreLight, token.moreDark, token.mediumLight, token.mediumDark].map(leg => [leg.r, leg.g, leg.b, leg.a])
      : [];

  it('names the twin for a colour, which no member-by-member map could for one that holds itself', () => {
    expect(looks.twin.hydration).toContain('ThemeColor');
    expect(looks.twin.hydration).not.toContain('of: ThemeColor');
    expect(looks.twin.runtime).toContain('ThemeColor');
  });

  it('revives the part look, its diffs and every colour on their twins, the nested ones too', () => {
    const record = AppThemeExtensions.value(theme(), name, Looks) as { ink: themeSlots.PartStyle };
    const ink = record.ink;
    const expected = looks.expected;

    expect(ink).toBeInstanceOf(themeSlots.PartStyle);
    expect(ink.hover).toBeInstanceOf(themeSlots.PartDiff);
    expect(ink.hover!.background).toBeInstanceOf(themeSlots.ThemeBrush);
    const hover = ink.hover!.background!.colors[0];
    expect(hover).toBeInstanceOf(themeSlots.ThemeColor);
    expect(hover.role).toBe(expected.hoverRole);
    expect(hover.opacity).toBe(expected.hoverOpacity);
    expect(hover.under).toBeInstanceOf(themeSlots.ThemeColor);
    expect(hover.under!.role).toBe(expected.hoverUnder);

    const foreground = ink.foreground!;
    expect(foreground.token).toBeInstanceOf(ColorToken);
    expect(foreground.token!.light).toEqual(expected.foregroundToken.light);
    expect(foreground.under).toBeInstanceOf(themeSlots.ThemeColor);
    expect(foreground.under!.role).toBe(expected.foregroundUnder);
  });

  it('holds the opacity as the single C# holds, and is a colour that answers what C# answers', () => {
    const record = AppThemeExtensions.value(theme(), name, Looks) as { ink: themeSlots.PartStyle };
    const ink = record.ink;

    expect(ink.pressed!.background!.colors[0].opacity).toBe(looks.expected.pressedOpacity);
    expect(ink.pressed!.background!.colors[0].opacity).toBe(Math.fround(1 / 3));
    expect(legs((ink.hover!.background!.resolve(photonTheme) as SolidBrush).color)).toEqual(looks.expected.hoverResolved);
    expect(legs(ink.foreground!.resolve(photonTheme))).toEqual(looks.expected.foregroundResolved);
  });
});
