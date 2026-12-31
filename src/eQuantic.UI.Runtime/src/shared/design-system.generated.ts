/**
 * GENERATED — do not edit. Every value comes from the C# design-system single source
 * (eQuantic.UI.Primitives). Regenerate: EQ_UPDATE_DESIGN_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (DesignSystemTsGeneratorTests pins this file byte-for-byte against the generator).
 */

import { ColorToken, ShadowSpec, SpaceScale, ThemeValues, TypeScaling, TypeStyle, VariantColors, codeTokenColor } from './value-types';
import type { AppTheme } from './value-types';
import type { ColorValue } from './nodes';
import { DataPalette, DivergingScale, StatusScale } from './data-palette';
import { Motion } from './motion.generated';
import type { MotionSpec } from './primitive-values';
import { hashesByValue } from '../utils/hash';
import { refusedValue } from '../utils/guards';
import { ButtonTheme, ChipTheme, IconButtonTheme, InputTheme, ProgressTheme, SegmentedTheme, SelectionControlsTheme, badgeTheme, buttonTheme, calendarTheme, cardTheme, chipTheme, controlsTheme, iconButtonTheme, inputTheme, listTheme, markdownTheme, menuTheme, modalTheme, navigationTheme, noticeTheme, progressTheme, segmentedTheme, selectionControlsTheme, tableTheme } from './theme-slots';

const c = (r: number, g: number, b: number, a: number): ColorValue => ({ r, g, b, a });
const t = (light: ColorValue, dark: ColorValue): ColorToken => new ColorToken(light, dark);

export const Space = {
  s1: 4,
  s2: 8,
  s3: 12,
  s4: 16,
  s5: 20,
  s6: 24,
  s8: 32,
  s10: 40,
  s12: 48,
  s16: 64,
  gutter: 16,
} as const;

export const Radius = {
  xs: 4,
  sm: 6,
  md: 10,
  lg: 14,
  xl: 20,
  full: 999,
} as const;

export const IconSize = {
  sm: 16,
  dense: 20,
  md: 24,
  lg: 32,
} as const;

export const Touch = {
  minTarget: 48,
  minPointerTarget: 24,
  pressCancelSlop: 12,
  wheelLine: 16,
  panZoomQuietMs: 150,
} as const;

export { Curve, Motion } from './motion.generated';

/**
 * How a theme times the movements it has a role for (C# `MotionRoles`): built from the config bag an object
 * initializer or a `with` lowers to, where a role left out is the design system's own.
 */
export class MotionRoles {
  readonly flight: MotionSpec;

  constructor(config?: Partial<MotionRoles>) {
    this.flight = config?.flight ?? Motion.flight;
  }

  static readonly default = new MotionRoles();
}
hashesByValue(MotionRoles);

/** The control ladder — every control of a given size measures the same (spec A12). */
export const Sizing = {
  avatar(size: string): number {
    switch (size) {
      case 'small': return 24;
      case 'medium': return 32;
      case 'large': return 40;
      case 'xLarge': return 56;
      case 'xSmall': return 20;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  avatarInitials(size: string): number {
    switch (size) {
      case 'small': return 10;
      case 'medium': return 13;
      case 'large': return 16;
      case 'xLarge': return 22;
      case 'xSmall': return 9;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  gap(size: string): number {
    switch (size) {
      case 'small': return 6;
      case 'medium': return 8;
      case 'large': return 8;
      case 'xLarge': return 10;
      case 'xSmall': return 4;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  height(size: string, density = 'comfortable'): number {
    if (density === 'compact') {
      switch (size) {
        case 'small': return 26;
        case 'medium': return 32;
        case 'large': return 40;
        case 'xLarge': return 48;
        case 'xSmall': return 20;
        default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
      }
    }
    switch (size) {
      case 'small': return 32;
      case 'medium': return 40;
      case 'large': return 48;
      case 'xLarge': return 56;
      case 'xSmall': return 24;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  hitTarget(size: string, density = 'comfortable'): number {
    if (density === 'compact') {
      switch (size) {
        case 'small': return 26;
        case 'medium': return 32;
        case 'large': return 40;
        case 'xLarge': return 48;
        case 'xSmall': return 24;
        default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
      }
    }
    switch (size) {
      case 'small': return 48;
      case 'medium': return 48;
      case 'large': return 48;
      case 'xLarge': return 56;
      case 'xSmall': return 48;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  icon(size: string): number {
    switch (size) {
      case 'small': return 16;
      case 'medium': return 20;
      case 'large': return 20;
      case 'xLarge': return 24;
      case 'xSmall': return 16;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  labelSize(size: string, density = 'comfortable'): number {
    if (density === 'compact') {
      switch (size) {
        case 'small': return 11.5;
        case 'medium': return 13;
        case 'large': return 14.5;
        case 'xLarge': return 15.5;
        case 'xSmall': return 11;
        default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
      }
    }
    switch (size) {
      case 'small': return 13;
      case 'medium': return 15;
      case 'large': return 16;
      case 'xLarge': return 17;
      case 'xSmall': return 12;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  paddingX(size: string, density = 'comfortable'): number {
    if (density === 'compact') {
      switch (size) {
        case 'small': return 8;
        case 'medium': return 12;
        case 'large': return 16;
        case 'xLarge': return 20;
        case 'xSmall': return 6;
        default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
      }
    }
    switch (size) {
      case 'small': return 12;
      case 'medium': return 16;
      case 'large': return 20;
      case 'xLarge': return 24;
      case 'xSmall': return 8;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  radius(size: string): number {
    switch (size) {
      case 'small': return 10;
      case 'medium': return 10;
      case 'large': return 10;
      case 'xLarge': return 14;
      case 'xSmall': return 6;
      default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);
    }
  },
  radioDot(density = 'comfortable'): number {
    return density === 'compact' ? 9 : 10;
  },
  selectionBox(density = 'comfortable'): number {
    return density === 'compact' ? 20 : 22;
  },
  switchHeight(density = 'comfortable'): number {
    return density === 'compact' ? 26 : 32;
  },
  switchThumb(density = 'comfortable'): number {
    return density === 'compact' ? 20 : 26;
  },
  switchTravel(density = 'comfortable'): number {
    return density === 'compact' ? 18 : 20;
  },
  switchWidth(density = 'comfortable'): number {
    return density === 'compact' ? 44 : 52;
  },
  buttonMinWidth: 64,
  switchInset: 3,
};

const variantColors: Record<string, VariantColors> = {
  primary: new VariantColors(
    t(c(0, 80, 160, 255), c(118, 186, 255, 255)).withMore(c(0, 80, 160, 255), c(174, 213, 254, 255)),
    t(c(255, 255, 255, 255), c(6, 38, 63, 255)),
    t(c(0, 66, 127, 255), c(155, 205, 255, 255)).withMore(c(0, 66, 127, 255), c(208, 231, 254, 255)),
    t(c(232, 241, 250, 255), c(15, 39, 64, 255)),
    t(c(0, 62, 126, 255), c(168, 205, 242, 255)).withMore(c(0, 62, 126, 255), c(176, 213, 250, 255)),
  ),
  secondary: new VariantColors(
    t(c(233, 237, 242, 255), c(36, 44, 54, 255)),
    t(c(58, 67, 80, 255), c(215, 221, 229, 255)),
    t(c(220, 226, 234, 255), c(46, 56, 68, 255)),
    t(c(233, 237, 242, 255), c(36, 44, 54, 255)),
    t(c(58, 67, 80, 255), c(215, 221, 229, 255)),
  ),
  destructive: new VariantColors(
    t(c(180, 35, 24, 255), c(255, 149, 140, 255)).withMore(c(174, 28, 18, 255), c(254, 192, 185, 255)),
    t(c(255, 255, 255, 255), c(59, 7, 4, 255)),
    t(c(143, 29, 29, 255), c(254, 192, 187, 255)).withMore(c(137, 22, 24, 255), c(254, 231, 229, 255)),
    t(c(252, 235, 234, 255), c(58, 18, 16, 255)),
    t(c(143, 29, 29, 255), c(244, 169, 164, 255)).withMore(c(143, 29, 29, 255), c(254, 192, 188, 255)),
  ),
  outline: new VariantColors(
    t(c(0, 0, 0, 0), c(0, 0, 0, 0)),
    t(c(23, 27, 33, 255), c(242, 244, 247, 255)),
    t(c(239, 241, 244, 255), c(28, 35, 43, 255)),
    t(c(0, 0, 0, 0), c(0, 0, 0, 0)),
    t(c(23, 27, 33, 255), c(242, 244, 247, 255)),
  ),
  ghost: new VariantColors(
    t(c(0, 0, 0, 0), c(0, 0, 0, 0)),
    t(c(23, 27, 33, 255), c(242, 244, 247, 255)),
    t(c(239, 241, 244, 255), c(28, 35, 43, 255)),
    t(c(0, 0, 0, 0), c(0, 0, 0, 0)),
    t(c(23, 27, 33, 255), c(242, 244, 247, 255)),
  ),
  link: new VariantColors(
    t(c(0, 80, 160, 255), c(129, 186, 243, 255)),
    t(c(0, 80, 160, 255), c(129, 186, 243, 255)),
    t(c(0, 66, 127, 255), c(168, 205, 242, 255)),
    t(c(0, 0, 0, 0), c(0, 0, 0, 0)),
    t(c(0, 80, 160, 255), c(129, 186, 243, 255)),
  ),
  success: new VariantColors(
    t(c(59, 122, 34, 255), c(137, 197, 98, 255)).withMore(c(39, 102, 5, 255), c(163, 225, 125, 255)),
    t(c(255, 255, 255, 255), c(18, 41, 10, 255)),
    t(c(44, 94, 23, 255), c(159, 210, 121, 255)).withMore(c(27, 75, 2, 255), c(186, 238, 148, 255)),
    t(c(237, 246, 230, 255), c(22, 41, 12, 255)),
    t(c(44, 94, 23, 255), c(181, 219, 151, 255)).withMore(c(43, 93, 22, 255), c(182, 220, 152, 255)),
  ),
  warning: new VariantColors(
    t(c(138, 90, 0, 255), c(232, 176, 75, 255)).withMore(c(123, 80, 4, 255), c(254, 197, 97, 255)),
    t(c(255, 255, 255, 255), c(46, 27, 2, 255)),
    t(c(110, 71, 0, 255), c(240, 192, 107, 255)).withMore(c(95, 62, 3, 255), c(255, 215, 148, 255)),
    t(c(251, 243, 223, 255), c(46, 32, 8, 255)),
    t(c(122, 82, 0, 255), c(238, 207, 143, 255)).withMore(c(113, 75, 1, 255), c(238, 207, 143, 255)),
  ),
  info: new VariantColors(
    t(c(12, 108, 134, 255), c(77, 196, 223, 255)).withMore(c(1, 97, 122, 255), c(109, 225, 252, 255)),
    t(c(255, 255, 255, 255), c(6, 43, 51, 255)),
    t(c(10, 84, 104, 255), c(111, 209, 231, 255)).withMore(c(2, 74, 92, 255), c(155, 236, 255, 255)),
    t(c(228, 243, 248, 255), c(10, 42, 50, 255)),
    t(c(10, 84, 104, 255), c(159, 220, 235, 255)),
  ),
  tertiary: new VariantColors(
    t(c(12, 108, 134, 255), c(77, 196, 223, 255)).withMore(c(1, 97, 122, 255), c(109, 225, 252, 255)),
    t(c(255, 255, 255, 255), c(6, 43, 51, 255)),
    t(c(10, 84, 104, 255), c(111, 209, 231, 255)).withMore(c(2, 74, 92, 255), c(155, 236, 255, 255)),
    t(c(228, 243, 248, 255), c(10, 42, 50, 255)),
    t(c(10, 84, 104, 255), c(159, 220, 235, 255)),
  ),
};

const typeScale: Record<string, TypeStyle> = {
  display: new TypeStyle(34, 40, 'extraBold', -0.4, TypeScaling.linear(0.3, 1.15)),
  heading: new TypeStyle(28, 34, 'bold', -0.3, TypeScaling.linear(0.5, 1.4)),
  title: new TypeStyle(20, 26, 'semiBold', -0.2, TypeScaling.linear(0.8, 1.6)),
  bodyL: new TypeStyle(17, 24, 'regular', 0, TypeScaling.linear(1, 2)),
  bodyM: new TypeStyle(15, 20, 'regular', 0, TypeScaling.linear(1, 2)),
  label: new TypeStyle(13, 16, 'semiBold', 0.1, TypeScaling.linear(1, 2)),
  caption: new TypeStyle(12, 16, 'medium', 0.2, TypeScaling.linear(1, 2)),
  titleSmall: new TypeStyle(15, 20, 'bold', -0.1, TypeScaling.linear(0.8, 1.6)),
  labelSmall: new TypeStyle(11, 15, 'medium', 0.1, TypeScaling.linear(1, 2)),
  overline: new TypeStyle(10, 14, 'extraBold', 1, TypeScaling.linear(0.6, 1.4)),
};

const elevations: ShadowSpec[][] = [
  [],
  [new ShadowSpec(0, 1, 3, 0, t(c(15, 23, 32, 26), c(0, 0, 0, 115)))],
  [new ShadowSpec(0, 2, 8, 0, t(c(15, 23, 32, 31), c(0, 0, 0, 122)))],
  [new ShadowSpec(0, 6, 16, -2, t(c(15, 23, 32, 41), c(0, 0, 0, 133)))],
  [new ShadowSpec(0, 12, 28, -4, t(c(15, 23, 32, 51), c(0, 0, 0, 143)))],
  [new ShadowSpec(0, 20, 44, -6, t(c(15, 23, 32, 66), c(0, 0, 0, 158)))],
];

const shapeScale: Record<string, number> = {
  none: 0,
  extraSmall: 4,
  small: 6,
  medium: 10,
  large: 14,
  extraLarge: 20,
  full: 999,
};

// The data palette: eight series slots in a FIXED order, the sequential ramp, the diverging
// pair, the de-emphasis gray and the four status steps (C# `DataPalette.Default`).
const defaultData = new DataPalette(
  [
    t(c(42, 120, 214, 255), c(57, 135, 229, 255)),
    t(c(235, 104, 52, 255), c(217, 89, 38, 255)),
    t(c(27, 175, 122, 255), c(25, 158, 112, 255)),
    t(c(237, 161, 0, 255), c(201, 133, 0, 255)),
    t(c(232, 123, 164, 255), c(213, 81, 129, 255)),
    t(c(0, 131, 0, 255), c(0, 131, 0, 255)),
    t(c(74, 58, 167, 255), c(144, 133, 233, 255)),
    t(c(227, 73, 72, 255), c(230, 103, 103, 255)),
  ],
  [
    t(c(205, 226, 251, 255), c(13, 54, 107, 255)),
    t(c(158, 197, 244, 255), c(24, 79, 149, 255)),
    t(c(109, 167, 236, 255), c(37, 106, 191, 255)),
    t(c(57, 135, 229, 255), c(57, 135, 229, 255)),
    t(c(37, 106, 191, 255), c(109, 167, 236, 255)),
    t(c(24, 79, 149, 255), c(158, 197, 244, 255)),
    t(c(13, 54, 107, 255), c(205, 226, 251, 255)),
  ],
  new DivergingScale(t(c(42, 120, 214, 255), c(57, 135, 229, 255)), t(c(240, 239, 236, 255), c(56, 56, 53, 255)), t(c(227, 73, 72, 255), c(230, 103, 103, 255))),
  t(c(137, 135, 129, 255), c(137, 135, 129, 255)),
  new StatusScale(
    t(c(12, 163, 12, 255), c(12, 163, 12, 255)),
    t(c(250, 178, 25, 255), c(250, 178, 25, 255)),
    t(c(236, 131, 90, 255), c(236, 131, 90, 255)),
    t(c(208, 59, 59, 255), c(208, 59, 59, 255)),
  ),
);
DataPalette.default = defaultData;

/** C# `ButtonTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
ButtonTheme.defineDefault(buttonTheme({"controls":{"container":{"small":{"shape":"medium","role":"label","type":[13,16,"semiBold",0.1,[1,1.3]],"iconSize":16},"medium":{"shape":"medium","role":"label","type":[15,19,"semiBold",0.1,[1,1.3]],"iconSize":20},"large":{"shape":"medium","role":"label","type":[16,20,"semiBold",0.1,[1,1.3]],"iconSize":20},"xLarge":{"shape":"large","role":"label","type":[17,21,"semiBold",0.1,[1,1.3]],"iconSize":24},"xSmall":{"shape":"small","role":"label","type":[12,15,"semiBold",0.1,[1,1.3]],"iconSize":16}},"compactContainer":{"small":{"type":[11.5,14.5,"semiBold",0.1,[1,1.3]]},"medium":{"type":[13,16,"semiBold",0.1,[1,1.3]]},"large":{"type":[14.5,18,"semiBold",0.1,[1,1.3]]},"xLarge":{"type":[15.5,19.5,"semiBold",0.1,[1,1.3]]},"xSmall":{"type":[11,14,"semiBold",0.1,[1,1.3]]}}},"minWidth":64,"container":{"all":{"foreground":{"role":"onBase"}},"primary":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"secondary":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"destructive":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"outline":{"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"hover":{"background":{"role":"surfaceSubtle"}},"pressed":{"background":{"role":"surfaceSubtle"}}},"ghost":{"hover":{"background":{"role":"surfaceSubtle"}},"pressed":{"background":{"role":"surfaceSubtle"}}},"link":{"padding":[6,0,6,0]},"success":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"warning":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"info":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"tertiary":{"background":{"role":"base"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}}}}));
/** C# `ProgressTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
ProgressTheme.defineDefault(progressTheme({"track":{"background":{"role":"surfaceSubtle"},"shape":"full","height":4},"indicator":{"background":{"role":"base"},"shape":"full"},"barSizes":{"small":{"track":{"height":3}},"large":{"track":{"height":8}},"xLarge":{"track":{"height":12}},"xSmall":{"track":{"height":2}}},"trackExtent":"whole","sweep":[1200,0,0,1,1],"refreshThreshold":64,"refreshSpinner":{"foreground":{"role":"base","of":"primary"},"iconSize":20},"skeleton":{"background":{"role":"surfaceSubtle"},"shape":"medium"},"skeletonLine":{"background":{"role":"surfaceSubtle"},"shape":"full","height":12},"skeletonCircle":{"background":{"role":"surfaceSubtle"},"shape":"full"},"skeletonGlint":{"role":"surfaceHighlight"},"shimmer":[1400,0,0,1,1]}));
/** C# `IconButtonTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
IconButtonTheme.defineDefault(iconButtonTheme({"controls":{"container":{"small":{"shape":"full","iconSize":16},"medium":{"shape":"full","iconSize":20},"large":{"shape":"full","iconSize":24},"xLarge":{"shape":"full","iconSize":24},"xSmall":{"shape":"full","iconSize":16}}},"container":{"standard":{"foreground":{"role":"textSecondary"},"hover":{"background":{"role":"surfaceSubtle"}},"pressed":{"background":{"role":"surfaceSubtle"}}},"tonal":{"background":{"role":"subtle"},"foreground":{"role":"onSubtle"},"hover":{"background":{"color":{"role":"subtle"},"mid":{"role":"pressed","opacity":0.24}}},"pressed":{"background":{"role":"pressed","opacity":0.24}}},"filled":{"background":{"role":"base"},"foreground":{"role":"onBase"},"hover":{"background":{"role":"hover"}},"pressed":{"background":{"role":"pressed"}}},"outline":{"foreground":{"role":"textSecondary"},"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"hover":{"background":{"role":"surfaceSubtle"}},"pressed":{"background":{"role":"surfaceSubtle"}}}},"selected":{"standard":{"foreground":{"role":"base"}},"outline":{"foreground":{"role":"base"}}}}));
/** C# `InputTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
InputTheme.defineDefault(inputTheme({"labelPlacement":"above","rest":{"container":{"padding":[14,0,14,0],"background":{"role":"surface"},"foreground":{"role":"textPrimary"},"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"shape":"medium","focus":{"border":{"sides":[[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"]],"align":"inside","overlay":false}},"disabled":{"background":{"role":"surfaceSubtle"}}},"label":{"foreground":{"role":"textSecondary"},"role":"label","disabled":{}},"input":{"foreground":{"role":"textPrimary"},"role":"bodyL","disabled":{}},"placeholder":{"foreground":{"role":"placeholder"},"role":"bodyL","disabled":{}},"prefix":{"foreground":{"role":"textMuted"},"role":"bodyL","disabled":{}},"suffix":{"foreground":{"role":"textMuted"},"role":"bodyL","disabled":{}},"leading":{"foreground":{"role":"textMuted"},"iconSize":20,"disabled":{}},"supporting":{"foreground":{"role":"textMuted"},"role":"caption","disabled":{}},"counter":{"foreground":{"role":"textMuted"},"role":"caption","disabled":{}}},"error":{"container":{"border":{"sides":[[1,{"role":"base","of":"destructive"},"solid"],[1,{"role":"base","of":"destructive"},"solid"],[1,{"role":"base","of":"destructive"},"solid"],[1,{"role":"base","of":"destructive"},"solid"]],"align":"inside","overlay":false},"focus":{"border":{"sides":[[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"]],"align":"inside","overlay":false}}},"supporting":{"foreground":{"role":"base","of":"destructive"}}},"search":{"rest":{"container":{"background":{"role":"surfaceSubtle"},"border":{"sides":[[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"shape":"full","focus":{"border":{"sides":[[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false}}},"input":{"role":"bodyM"},"placeholder":{"role":"bodyM"},"trailing":{"foreground":{"role":"textMuted"},"shape":"full","iconSize":20,"hover":{"background":{"color":{"role":"surfaceSubtle","of":"primary"},"mid":{"role":"border"}}},"pressed":{"background":{"role":"border"}}}}},"picker":{"rest":{"container":{"padding":[12,0,12,0],"hover":{"border":{"sides":[[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"]],"align":"inside","overlay":false}},"focus":{"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false}},"disabled":{"background":{"role":"surface"},"opacity":0.38}},"input":{"role":"bodyM"},"placeholder":{"foreground":{"role":"textMuted"},"role":"bodyM"},"trailing":{"foreground":{"role":"textSecondary"},"iconSize":16,"disabled":{}}},"gap":8},"upload":{"rest":{"container":{"background":{"role":"surfaceSubtle"}}}},"gap":10,"labelGap":6,"supportingGap":5,"cutoutPadding":4,"multilinePadding":[14,8,14,8],"panelElevation":2}));
/** C# `SelectionControlsTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
SelectionControlsTheme.defineDefault(selectionControlsTheme({"checkbox":{"rest":{"box":{"border":{"sides":[[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"shape":"extraSmall","width":22,"height":22,"disabled":{}},"mark":{"foreground":{"role":"onBase","of":"primary"},"iconSize":16,"disabled":{}},"label":{"foreground":{"role":"textPrimary"},"role":"bodyM","disabled":{"foreground":{"role":"textMuted"}}}},"compact":{"box":{"width":20,"height":20}},"selected":{"box":{"background":{"role":"base","of":"primary"},"border":{"sides":[[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false}}},"mixed":{"box":{"background":{"role":"base","of":"primary"},"border":{"sides":[[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"],[0,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false}}},"error":{"box":{"border":{"sides":[[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"],[2,{"role":"base","of":"destructive"},"solid"]],"align":"inside","overlay":false}}},"selectedError":{"box":{"border":{"sides":[[0,{"role":"base","of":"destructive"},"solid"],[0,{"role":"base","of":"destructive"},"solid"],[0,{"role":"base","of":"destructive"},"solid"],[0,{"role":"base","of":"destructive"},"solid"]],"align":"inside","overlay":false}}},"gap":12},"radio":{"rest":{"ring":{"border":{"sides":[[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"],[2,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"shape":"full","width":22,"height":22,"disabled":{}},"dot":{"background":{"role":"base","of":"primary"},"shape":"full","width":10,"height":10,"disabled":{}},"label":{"foreground":{"role":"textPrimary"},"role":"bodyM","disabled":{"foreground":{"role":"textMuted"}}},"title":{"foreground":{"role":"textMuted"},"role":"caption","disabled":{}}},"compact":{"ring":{"width":20,"height":20},"dot":{"width":9,"height":9}},"selected":{"ring":{"border":{"sides":[[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"],[2,{"role":"base","of":"primary"},"solid"]],"align":"inside","overlay":false}}},"gap":12,"rowHeight":44,"optionGap":4},"switch":{"rest":{"track":{"background":{"role":"borderStrong"},"shape":"full","width":52,"height":32},"handle":{"background":{"role":"surface"},"shape":"full","width":26,"height":26,"elevation":1,"disabled":{}}},"compact":{"track":{"width":44,"height":26},"handle":{"width":20,"height":20}},"selected":{"track":{"background":{"role":"base","of":"primary"}}}},"slider":{"activeTrack":{"background":{"role":"base"},"height":4,"transition":{"channels":1,"durationMs":100,"delayMs":0,"easing":{"x1":0.2,"y1":0,"x2":0,"y2":1}},"disabled":{"background":{"role":"borderStrong"}}},"inactiveTrack":{"background":{"role":"surfaceSubtle"},"height":4,"transition":{"channels":1,"durationMs":100,"delayMs":0,"easing":{"x1":0.2,"y1":0,"x2":0,"y2":1}},"disabled":{}},"handle":{"background":{"role":"surface"},"border":{"sides":[[1,{"role":"border"},"solid"],[1,{"role":"border"},"solid"],[1,{"role":"border"},"solid"],[1,{"role":"border"},"solid"]],"align":"inside","overlay":false},"shape":"full","width":24,"height":24,"elevation":2,"transition":{"channels":1,"durationMs":100,"delayMs":0,"easing":{"x1":0.2,"y1":0,"x2":0,"y2":1}},"disabled":{}},"handleGap":0,"minWidth":120}}));
/** C# `SegmentedTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
SegmentedTheme.defineDefault(segmentedTheme({"overflow":"truncate","track":{"padding":[3,3,3,3],"background":{"role":"surfaceSubtle"}},"segment":{"foreground":{"role":"textSecondary"},"transition":{"channels":9,"durationMs":100,"delayMs":0,"easing":{"x1":0.2,"y1":0,"x2":0,"y2":1}}},"selected":{"background":{"role":"surface"},"foreground":{"role":"textPrimary"},"elevation":1},"gap":0,"stepper":{"container":{"background":{"role":"surface"},"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false}},"button":{"foreground":{"role":"textPrimary"},"iconSize":20,"disabled":{"foreground":{"role":"textMuted"}}},"value":{"foreground":{"role":"textPrimary"},"disabled":{"foreground":{"role":"textMuted"}}}}}));
/** C# `ChipTheme.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */
ChipTheme.defineDefault(chipTheme({"gap":6,"container":{"all":{"padding":[12,0,12,0],"foreground":{"role":"textPrimary"},"shape":"full","role":"caption","type":[13,16,"semiBold",0,[1,1.3]],"iconSize":16},"filter":{"border":{"sides":[[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"],[1,{"role":"borderStrong"},"solid"]],"align":"inside","overlay":false},"hover":{"background":{"role":"surfaceSubtle"}},"pressed":{"background":{"role":"surfaceSubtle"}}},"input":{"background":{"role":"surfaceSubtle"}},"tag":{"background":{"role":"subtle"},"foreground":{"role":"onSubtle"}}},"selected":{"filter":{"background":{"role":"subtle","of":"primary"},"foreground":{"role":"onSubtle","of":"primary"},"border":{"sides":[[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"],[1,{"role":"base","of":"primary"},"solid"]],"align":"inside","overlay":false},"hover":{"background":{"color":{"role":"subtle","of":"primary"},"mid":{"role":"base","of":"primary"}}},"pressed":{"background":{"role":"pressed","of":"primary","opacity":0.24}}}},"remove":{"foreground":{"role":"textMuted"},"iconSize":20}}));

export const photonTheme: AppTheme = {
  background: t(c(245, 246, 248, 255), c(12, 15, 19, 255)),
  surface: t(c(255, 255, 255, 255), c(20, 24, 30, 255)),
  surfaceSubtle: t(c(239, 241, 244, 255), c(28, 35, 43, 255)),
  surfaceHighlight: t(c(255, 255, 255, 140), c(255, 255, 255, 18)),
  border: t(c(226, 229, 234, 255), c(42, 50, 61, 255)).withMore(c(140, 143, 148, 255), c(92, 101, 113, 255)),
  borderStrong: t(c(201, 206, 214, 255), c(76, 86, 100, 255)).withMore(c(109, 113, 120, 255), c(118, 129, 144, 255)),
  textPrimary: t(c(23, 27, 33, 255), c(242, 244, 247, 255)),
  textSecondary: t(c(75, 85, 99, 255), c(199, 209, 220, 255)).withMore(c(43, 52, 65, 255), c(222, 233, 244, 255)),
  textMuted: t(c(95, 107, 122, 255), c(172, 183, 197, 255)).withMore(c(71, 82, 97, 255), c(197, 209, 223, 255)),
  textInverse: t(c(255, 255, 255, 255), c(23, 27, 33, 255)),
  focusRing: t(c(0, 80, 160, 255), c(129, 186, 243, 255)),
  linkColor: t(c(0, 80, 160, 255), c(129, 186, 243, 255)),
  scrim: t(c(11, 14, 18, 102), c(0, 0, 0, 143)),
  selection: t(c(0, 80, 160, 71), c(129, 186, 243, 71)),
  placeholder: t(c(95, 107, 122, 255), c(172, 183, 197, 255)).withMore(c(71, 82, 97, 255), c(197, 209, 223, 255)),
  scrollbarThumb: t(c(95, 107, 122, 140), c(172, 183, 197, 140)).withMore(c(71, 82, 97, 140), c(197, 209, 223, 140)),
  scrollbarTrack: t(c(239, 241, 244, 255), c(28, 35, 43, 255)),
  data: defaultData,
  values: ThemeValues.none,
  disabledOpacity: 0.38,
  spacing: SpaceScale.default,
  motionRoles: MotionRoles.default,
  controls: controlsTheme({"height":{"comfortable":{"small":32,"medium":40,"large":48,"xLarge":56,"xSmall":24},"compact":{"small":26,"medium":32,"large":40,"xLarge":48,"xSmall":20}},"paddingX":{"comfortable":{"small":12,"medium":16,"large":20,"xLarge":24,"xSmall":8},"compact":{"small":8,"medium":12,"large":16,"xLarge":20,"xSmall":6}},"gap":{"small":6,"medium":8,"large":8,"xLarge":10,"xSmall":4},"container":{"small":{"shape":"medium","type":[13,16,"semiBold",0.1,[1,2]],"iconSize":16},"medium":{"shape":"medium","type":[15,18.5,"semiBold",0.1,[1,2]],"iconSize":20},"large":{"shape":"medium","type":[16,19.5,"semiBold",0.1,[1,2]],"iconSize":20},"xLarge":{"shape":"large","type":[17,21,"semiBold",0.1,[1,2]],"iconSize":24},"xSmall":{"shape":"small","type":[12,15,"semiBold",0.1,[1,2]],"iconSize":16}},"compactContainer":{"small":{"type":[11.5,14,"semiBold",0.1,[1,2]]},"medium":{"type":[13,16,"semiBold",0.1,[1,2]]},"large":{"type":[14.5,18,"semiBold",0.1,[1,2]]},"xLarge":{"type":[15.5,19,"semiBold",0.1,[1,2]]},"xSmall":{"type":[11,13.5,"semiBold",0.1,[1,2]]}}}),
  button: ButtonTheme.default,
  modal: modalTheme({"dialogMaxWidth":480,"dialogShape":"extraLarge","dialogElevation":5,"dialogPadding":[20,20,20,20],"dialogGap":20,"dialogTextGap":8,"dialogActionGap":8,"dialogGutter":24,"bottomSheetShape":"extraLarge","bottomSheetElevation":4,"bottomSheetPadding":[20,12,20,24],"bottomSheetGap":12,"handleWidth":32,"handleHeight":4,"drawerElevation":3,"drawerPadding":[16,16,16,16]}),
  menu: menuTheme({"panelShape":"medium","panelBorderWidth":1,"panelElevation":2,"popoverPadding":[12,12,12,12],"menuMinWidth":180,"menuPadding":[0,4,0,4],"itemPadding":[12,0,12,0],"itemGap":8,"tooltipShape":"small","tooltipPadding":[8,4,8,4]}),
  notice: noticeTheme({"toastShape":"full","toastElevation":3,"toastPadding":[16,12,16,12],"toastMaxWidth":480,"toastDot":8,"toastGap":12,"toastMargin":[16,24,16,24],"bannerShape":"large","bannerPadding":[14,12,14,12],"bannerIconGap":10,"bannerGap":4,"bannerTextSize":13,"bannerLineHeight":18,"bannerTitleWeight":"semiBold","bannerBodyWeight":"regular","consentShape":"large","consentElevation":2,"consentBorderWidth":1,"consentPadding":[16,16,16,16]}),
  progress: ProgressTheme.default,
  card: cardTheme({"shape":"large","borderWidth":1,"elevation":1}),
  navigation: navigationTheme({"tabHeight":48,"tabLabelSize":14,"tabLabelLineHeight":18,"tabLabelWeight":"semiBold","tabSelectedLabelWeight":"bold","tabLabelTracking":0.1,"indicatorThickness":3,"indicatorInset":16,"indicatorRadius":2,"pillRadius":999,"pillPressOpacity":0.4,"pillLabelGap":2,"barHeight":56,"barIconSize":24,"barPillWidth":56,"barPillHeight":26,"barLabelSize":11,"barLabelLineHeight":14,"barLabelWeight":"bold","barLabelTracking":0.1,"railWidth":80,"railPaddingY":12,"railGap":8,"railItemHeight":56,"railIconSize":20,"railPillWidth":52,"railPillHeight":30,"railSelectedLabelSize":12,"railSelectedLabelLineHeight":16,"railSelectedLabelWeight":"bold","railBorderWidth":1,"appBarHeight":56,"appBarPaddingX":4,"titleSize":20,"titleLineHeight":26,"titleWeight":"semiBold","titleInset":12,"titleGap":8,"scrolledElevation":2,"crumbGap":4,"separatorSize":16,"pageCellSize":30,"pageGap":3,"paginationGap":8,"pageRadius":6,"dotSize":6,"currentDotWidth":18,"dotGap":4,"dotRadius":999}),
  list: listTheme({"itemHeight":52,"twoLineItemHeight":68,"threeLineItemHeight":88,"itemPaddingX":16,"itemPaddingY":8,"itemGap":12,"textGap":2,"titleSize":15,"titleLineHeight":20,"titleWeight":"medium","dividerThickness":1,"dividerInset":16,"headerHeight":48,"sectionPaddingX":12,"sectionPaddingBottom":12,"headerGap":8,"chevronSize":16,"swipeActionWidth":96,"swipeActionGap":3,"swipeIconSize":20}),
  table: tableTheme({"cellPaddingX":12,"cellPaddingY":8,"columnGap":12,"rowMinHeight":44,"dataRowHeight":52,"selectionColumnWidth":44,"headerUppercase":true,"headerIconGap":4,"sortIconSize":16,"borderWidth":1}),
  badge: badgeTheme({"ringWidth":2,"dotSize":8,"countHeight":16,"countPaddingX":4,"countLabelSize":10,"countLabelLineHeight":12,"countLabelWeight":"bold","avatarSize":{"small":24,"medium":32,"large":40,"xLarge":56,"xSmall":20},"avatarLabelSize":{"small":10,"medium":13,"large":16,"xLarge":22,"xSmall":9},"avatarLabelWeight":"semiBold","avatarGlyphSize":{"small":16,"medium":20,"large":24,"xLarge":32,"xSmall":16},"wellSize":64,"wellIconSize":32,"emptyPaddingX":16,"emptyPaddingY":48,"wellGap":16,"bodyGap":6,"actionsGap":20,"actionSpacing":8,"emptyTitleSize":20,"emptyTitleLineHeight":26,"emptyTitleWeight":"semiBold"}),
  calendar: calendarTheme({"cellSize":44,"weekdayHeight":28,"headerGap":4,"gap":8,"titleRole":"titleSmall","weekdayRole":"caption","dayRole":"bodyM","todayRingWidth":1.5,"panelRadius":10,"panelBorderWidth":1,"panelElevation":2,"panelPadding":12,"openerIconSize":20}),
  markdown: markdownTheme({"heading1":"heading","heading2":"title","heading3":"titleSmall","heading4":"label","body":"bodyM","blockGap":14,"codeLineNumbers":false,"codeInverse":false,"headingSpace":10,"subheadingSpace":6,"inlineCodeMaxSize":13.5,"quoteIndent":16,"quotePaddingY":2,"quoteRuleWidth":3,"listGap":8,"markerGap":10,"listIndent":20,"tableRadius":12,"tableBorderWidth":1,"tableCellPaddingX":14,"tableHeaderPaddingY":10,"tableCellPaddingY":11}),
  iconButton: IconButtonTheme.default,
  input: InputTheme.default,
  selectionControls: SelectionControlsTheme.default,
  segmented: SegmentedTheme.default,
  chip: ChipTheme.default,
  colors(variant: string): VariantColors {
    return variantColors[variant] ?? variantColors.primary;
  },
  type(role: string): TypeStyle {
    return typeScale[role] ?? typeScale.bodyL;
  },
  elevation(level: number): ShadowSpec[] {
    return elevations[Math.max(0, Math.min(5, Math.trunc(level)))];
  },
  shape(scale: string): number {
    return shapeScale[scale] ?? shapeScale.medium;
  },
  code(kind: string): ColorToken {
    if (kind === 'function') return t(c(107, 63, 160, 255), c(196, 167, 245, 255)).withMore(c(85, 40, 138, 255), c(217, 196, 251, 255));
    if (kind === 'parameter') return t(c(148, 48, 107, 255), c(240, 166, 203, 255)).withMore(c(122, 31, 84, 255), c(247, 195, 221, 255));
    return codeTokenColor(this, kind);
  },
};

export interface PhotonTheme extends AppTheme {}
/** The default theme by its name in C#: `PhotonTheme.Instance`, and `new PhotonTheme()` for another of it. */
export class PhotonTheme {
  static readonly instance: AppTheme = Object.setPrototypeOf(photonTheme, PhotonTheme.prototype);
  constructor() {
    Object.assign(this, photonTheme);
  }
}
