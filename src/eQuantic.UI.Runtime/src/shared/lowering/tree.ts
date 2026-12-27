/**
 * The lowering of the component tree: a component lowers to what its position built, an inherited component to its child
 * (C# twin: `WebLoweringVisitor.cs`).
 */

import type { HtmlNode } from '../../core/types';
import { directionSetBy, faceNames, getPhotonTheme, sameFaces, spaceScaleOf, themeSetBy, type FaceNames } from '../photon-context';
import type { InheritedNode, VisualNodeValue } from '../nodes';
import type { AppTheme, SpaceScale, TypeScale } from '../value-types';
import { px, REM_VARIABLE } from '../css-values';
import { declareFamily } from '../face-declarations';
import { faceVariable, FONT_FAMILY_VARIABLE, FONT_MONO_VARIABLE } from '../face-stacks';
import { reachedInto, writeByRule } from '../lowered-records';
import { SPACE_STEPS, spaceVariable } from '../space-steps';
import { mergeAtomicDeclaration } from '../style-atomizer';
import type { LoweringContext, LoweringStrategy } from './registry';
import { prependClass, rungValue } from './styles';
import { frameOf, lowerNode } from './walk';

/**
 * A value for a subtree, lowered as its child one step down (C# `Visit(InheritedComponent)`). A
 * `Directionality` is the one the page itself hears (#1568): it writes `dir` on its child's own element,
 * so every start and end the subtree writes as logical CSS mirrors under it, and a direction that changes
 * rewrites one attribute. It adds no element, which would take what a parent writes on its child; an
 * element that already says its direction keeps it, so the nearest `Directionality` wins. A `Theme` is the
 * other one, for its faces (`lowerTheme`).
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

/**
 * A `Theme`'s subtree, lowered under the theme's faces (C# `WebLoweringVisitor.LowerTheme`, #2300): where they
 * differ from the faces in effect above it, the theme writes a face scope on its child's own element, the
 * marker class and both face variables as atomic classes, WHOLE, and nothing where the faces are the ones in
 * effect, so the markup of a page whose sections name no other faces does not change. Faces compare by the names
 * a page spells (`sameFaces`): a family name names one family. Deciding reads what the child lowered to, whether a nearer section already scoped it, so the child is
 * never lowered again alone past a decision its own lowering fed (`reachedInto`): a child that gains a section
 * of its own would carry both. A family of the theme that ships its files is declared in the document.
 */
function lowerTheme(
  node: InheritedNode,
  theme: AppTheme,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const outerTheme = context.faces ?? getPhotonTheme();
  const child = lowerNode(node.child, { ...context, faces: theme }, horizontalAxis, path + '/0');
  return scopeWhereSpacingDiffers(scopeWhereFacesDiffer(child, theme, faceNames(outerTheme)), theme, spaceScaleOf(outerTheme));
}

/**
 * The face scope of `theme` on `element`, the root of what is drawn in it, where its faces differ from
 * `outer`, the faces in effect where it stands: a `Theme`'s child, and the root of a bridge drawn in a theme
 * of its own (C# `ScopeWhereFacesDiffer`). Deciding reads what the element lowered to, so its component is
 * never lowered again alone past the decision. The scale of its spacing is scoped the same way, after its faces
 * (`scopeWhereSpacingDiffers`).
 */
export function scopeWhereFacesDiffer(element: HtmlNode | null, theme: AppTheme, outer: FaceNames): HtmlNode | null {
  const faces = faceNames(theme);
  if (sameFaces(outer, faces) || !element || element.tag === '#text') return element;
  reachedInto(element);
  if (carries(element, FACE_SCOPE)) return element;
  scopeFaces(element, theme, faces);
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

/** The class of the element a section's spacing scale is declared on (C# `WebLoweringVisitor.SpaceScope`, #2448). */
export const SPACE_SCOPE = 'eq-space-scope';

/**
 * The space scope of `theme`'s scale on `element`, the root of what is drawn in it, where it differs from `outer`, the
 * scale in effect where it stands, and no nearer scope stands on it already (C# `ScopeWhereSpacingDiffers`): the marker
 * and the ten `--eq-space-*` variables as atomic classes, WHOLE, so every step the subtree writes as `var(--eq-space-s4)`
 * resolves to the section's own dp where the cascade reads it. No element is added, and no rule: a custom property
 * inherits by itself. A scale equal to the one in effect writes nothing, so a page whose sections name no other scale
 * does not change by a byte.
 */
export function scopeWhereSpacingDiffers(element: HtmlNode | null, theme: AppTheme, outer: SpaceScale): HtmlNode | null {
  const scale = spaceScaleOf(theme);
  if (scale.equals(outer) || !element || element.tag === '#text') return element;
  reachedInto(element);
  if (carries(element, SPACE_SCOPE)) return element;
  prependClass(element, SPACE_SCOPE);
  for (const step of SPACE_STEPS) mergeAtomicDeclaration(element, spaceVariable(step), rungValue(scale.of(step)));
  return element;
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
