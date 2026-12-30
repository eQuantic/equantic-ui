/**
 * The lowering of the component tree: a component lowers to what its position built, an inherited component to its child
 * (C# twin: `WebLoweringVisitor.cs`).
 */

import type { HtmlNode } from '../../core/types';
import { directionSetBy, faceNames, sameFaces, sectionInEffect, setSection, spaceScaleOf, themeSetBy, type FaceNames, type Section } from '../photon-context';
import type { InheritedNode, VisualNodeValue } from '../nodes';
import type { AppTheme, SpaceScale, TypeScale } from '../value-types';
import { px, REM_VARIABLE } from '../css-values';
import { declareFamily } from '../face-declarations';
import { faceVariable, FONT_FAMILY_VARIABLE, FONT_MONO_VARIABLE } from '../face-stacks';
import { COLOR_SCOPE, INK_VARIABLE } from '../markers';
import { reachedInto, writeByRule } from '../lowered-records';
import { SPACE_STEPS, spaceVariable } from '../space-steps';
import { asVariable, blockClass, HEADER_COLLAPSED, mergeAtomicClass, mergeAtomicDeclaration, restateUnder, restingDeclaration } from '../style-atomizer';
import { collapsedFrom } from '../collapsed-look';
import { colorsOf, sameColors, SCROLLBARS } from '../theme-colors';
import type { LoweringContext, LoweringStrategy } from './registry';
import { prependClass, rungValue } from './styles';
import { frameOf, lowerNode } from './walk';

/**
 * A value for a subtree, lowered as its child one step down (C# `Visit(InheritedComponent)`). A
 * `Directionality` is the one the page itself hears (#1568): it writes `dir` on its child's own element,
 * so every start and end the subtree writes as logical CSS mirrors under it, and a direction that changes
 * rewrites one attribute. It adds no element, which would take what a parent writes on its child; an
 * element that already says its direction keeps it, so the nearest `Directionality` wins. A `Theme` is the
 * other one, for its faces, its spacing and its colours (`lowerTheme`).
 */
export function lowerInherited(
  node: InheritedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const theme = themeSetBy(node);
  if (theme) return lowerTheme(node, theme, context, horizontalAxis, path);
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const direction = directionSetBy(node);
  if (direction !== null && child) {
    writeByRule(child, (root) => {
      if (root.tag !== '#text') root.attributes['dir'] ??= direction === 'rightToLeft' ? 'rtl' : 'ltr';
    });
  }
  return child;
}

/** The class of the element a section's faces are scoped on (C# `WebLoweringVisitor.FaceScope`, #2300). */
export const FACE_SCOPE = 'eq-face-scope';

/** The class of the element a section's spacing scale is declared on (C# `WebLoweringVisitor.SpaceScope`, #2448). */
export const SPACE_SCOPE = 'eq-space-scope';

/**
 * A `Theme`'s subtree, lowered in the theme's section (C# `WebLoweringVisitor.LowerTheme`, #2300): its faces, its spacing
 * and its colours are in effect below it, and are scoped on its child's own element where they differ from the ones in
 * effect above.
 */
function lowerTheme(
  node: InheritedNode,
  theme: AppTheme,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const inner = sectionOf(theme, sectionInEffect());
  const outer = setSection(inner);
  let child: HtmlNode | null;
  try {
    child = lowerNode(node.child, { ...context, textPrimary: inner.colors.textPrimary }, horizontalAxis, path + '/0');
  } finally {
    setSection(outer);
  }
  return scopeSection(child, inner, outer, context.underForeground);
}

/** The section of `theme` where `outer` is in effect. */
export function sectionOf(theme: AppTheme, outer: Section): Section {
  return { theme, colors: sameColors(theme, outer.colors) ? outer.colors : theme };
}

/**
 * What `inner` scopes on `element`, the root of what is drawn in it, where `outer` is in effect: its faces, its spacing and
 * its colours, each where it differs (C# `Scope`). A `Theme`'s child, and the root of a bridge drawn in a theme of its own.
 */
export function scopeSection(element: HtmlNode | null, inner: Section, outer: Section, underForeground = false): HtmlNode | null {
  if (!element || element.tag === '#text') return element;
  scopeWhereFacesDiffer(element, inner.theme, faceNames(outer.theme));
  scopeWhereSpacingDiffers(element, spaceScaleOf(inner.theme), spaceScaleOf(outer.theme));
  scopeWhereColorsDiffer(element, inner.colors, outer.colors, underForeground);
  return element;
}

/**
 * The root of a tree lowered at a text size its host STATED: `--eq-rem` written on it as 16 × factor px, so the parameter
 * means on the web what it means on Photon, whatever the browser's own font size (C# twin: `ScopeTypeScale`). A bridge
 * handed `TypeScale.Proportional(1.3f)` wrote it on the server, and this is what keeps the client's render from dropping it.
 * A tree at the platform's default, or at none stated, writes nothing: the theme's stylesheet declares `1rem`.
 */
export function scopeTypeScale(element: HtmlNode | null, scale: TypeScale | undefined): HtmlNode | null {
  if (!element || element.tag === '#text' || !scale || scale.factor === 1) return element;
  reachedInto(element);
  mergeAtomicDeclaration(element, REM_VARIABLE, px(Math.fround(16 * scale.factor)));
  return element;
}

/**
 * The face scope of `theme` on `element` where its faces differ from `outer`, the faces in effect where it stands (C#
 * `ScopeWhereFacesDiffer`): the marker class and both face variables as atomic classes, WHOLE, and nothing where the faces
 * are the ones in effect, so the markup of a page whose sections name no other faces does not change. Faces compare by the
 * names a page spells (`sameFaces`): a family name names one family. Deciding reads what the element lowered to, whether a
 * nearer section already scoped it, so its component is never lowered again alone past the decision (`reachedInto`): a
 * child that gains a section of its own would carry both. A family of the theme that ships its files is declared in the
 * document.
 */
function scopeWhereFacesDiffer(element: HtmlNode, theme: AppTheme, outer: FaceNames): void {
  const faces = faceNames(theme);
  if (sameFaces(outer, faces)) return;
  reachedInto(element);
  if (!carries(element, FACE_SCOPE)) scopeFaces(element, theme, faces);
}

/**
 * The space scope of `scale` on `element`, where it differs from `outer`, the scale in effect where it stands, and no
 * nearer scope stands on it already (C# `ScopeWhereSpacingDiffers`): the marker and the ten `--eq-space-*` variables as
 * atomic classes, WHOLE, so every step the subtree writes as `var(--eq-space-s4)` resolves to the section's own dp where
 * the cascade reads it. No element is added, and no rule: a custom property inherits by itself. A scale equal to the one in
 * effect writes nothing, so a page whose sections name no other scale does not change by a byte.
 */
function scopeWhereSpacingDiffers(element: HtmlNode, scale: SpaceScale, outer: SpaceScale): void {
  if (scale.equals(outer)) return;
  reachedInto(element);
  if (carries(element, SPACE_SCOPE)) return;
  prependClass(element, SPACE_SCOPE);
  for (const step of SPACE_STEPS) mergeAtomicDeclaration(element, spaceVariable(step), rungValue(scale.of(step)));
}

/**
 * The colour scope of `theme` on `element`, where its colours are not `outer`'s and no nearer scope stands on it already
 * (C# `ScopeWhereColorsDiffer`, #2310, #2311): the marker, and every `--eq-color-*` of the theme in ONE class. Two colours
 * inherit as computed values, so the scope says them again where the element says none: the INK, unless a foreground is in
 * effect above, which wins over a section's, and the browser's SCROLLBARS, in the section's pair when its theme states them
 * and the platform's when only the one outside does. Written by a rule that reads the element, so a component whose root it
 * is can still be lowered alone (`writeByRule`). Nothing where the colours are the ones in effect.
 */
function scopeWhereColorsDiffer(element: HtmlNode, theme: AppTheme, outer: AppTheme, underForeground: boolean): void {
  if (theme === outer) return;
  const colors = colorsOf(theme);
  const scrollbars = colors.statesScrollbars ? SCROLLBARS : colorsOf(outer).statesScrollbars ? 'auto' : null;
  writeByRule(element, (root) => {
    const sayUnsaid = (prop: string, value: string): boolean => {
      if (restingDeclaration(root, prop) !== undefined) return false;
      mergeAtomicDeclaration(root, prop, value, theme);
      return true;
    };
    if (!carries(root, COLOR_SCOPE)) {
      prependClass(root, COLOR_SCOPE);
      mergeAtomicClass(root, blockClass(colors.block));
      // A header's collapsed colour outranks the resting one at every fraction, so it starts from the same ink.
      if (!underForeground && sayUnsaid('color', `var(${INK_VARIABLE}, ${colors.textPrimary})`))
        restateUnder(root, HEADER_COLLAPSED, 'color', (color) => collapsedFrom(color, asVariable(colors.textPrimary, theme)));
    }
    if (scrollbars) sayUnsaid('scrollbar-color', scrollbars);
  });
}

/** Writes the face scope of `theme`'s `faces` on `element` (C# `ScopeFaces`). */
function scopeFaces(element: HtmlNode, theme: AppTheme, faces: FaceNames): void {
  prependClass(element, FACE_SCOPE);
  mergeAtomicDeclaration(element, FONT_FAMILY_VARIABLE, faceVariable(faces.text, false));
  mergeAtomicDeclaration(element, FONT_MONO_VARIABLE, faceVariable(faces.mono, true));
  if (faces.text !== null) declareFamily(theme.textFamily);
  if (faces.mono !== null) declareFamily(theme.monoFamily);
}

/** Whether `element`'s class attribute holds `className`. */
function carries(element: HtmlNode, className: string): boolean {
  return (element.attributes['class'] ?? '').split(' ').includes(className);
}

/**
 * C# twin: `WebLoweringVisitor.cs`, `Visit(UiComponent)`.
 */
export const componentStrategy: LoweringStrategy<'component'> = {
  stands: true,
  lower: (node, context, horizontalAxis, path) => {
    // A FRAME OF A LIVE TREE built it already, through the owner's boundary and with the server's
    // data in front of it, with the instance its position keeps (C# `Visit(UiComponent)` with a
    // frame). What it built is lowered as it stands, one step down (path/~), a step the scope of a
    // grid's ids reads past (pathScope).
    // Inside its position, so a component found there is the one the engine placed below this
    // one, even when it is this same instance again (C# twin, #1544).
    const frame = frameOf(context);
    const { built, position } = frame.at(node);
    if (!built) return null;
    return frame.within(position, () =>
      lowerNode(built as unknown as VisualNodeValue, context, horizontalAxis, path + '/~'),
    );
  },
};

/**
 * An inherited component holds a value for its subtree and draws nothing of its own: every pass
 * draws its child as if it were not there (the C# `WebLoweringVisitor`). Who depends on its value
 * is the element engine's to track, which drives the browser from E3b.
 * C# twin: `WebLoweringVisitor.cs`, `Visit(InheritedComponent)`.
 */
export const inheritedStrategy: LoweringStrategy<'inherited'> = { lower: (node, context, horizontalAxis, path) => lowerInherited(node, context, horizontalAxis, path) };
