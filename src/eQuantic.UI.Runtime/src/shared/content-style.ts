import type { TextAlignmentValue, TypeRoleValue } from './enums.generated';
import { hashesByValue } from '../utils/hash';
import { requireIconSize } from './icon-size';
import type { ContentStyleValue, TypeStyleValue } from './nodes';
import { initialize, type Settled } from '../utils/initializer';

/**
 * Mirror of the C# `ContentStyle` record (#1577): the look a box hands the text and icons inside it
 * when they name none of their own, Flutter's `DefaultTextStyle` and `IconTheme`. Every member is
 * optional and means "the one around this box".
 *
 * Built from the transpiled initializer's config object (`new ContentStyle({ role: 'label' })`);
 * `merge` also takes the plain object a hydration payload carries.
 */
export class ContentStyle implements ContentStyleValue, Settled {
  /** The role a text that names none is set in. */
  role?: TypeRoleValue | null;
  /** The type style over the role's, which reaches only a text that took this look's role. */
  type?: TypeStyleValue | null;
  /** The line limit a text that names none is cut to; 0 is no limit. */
  maxLines?: number | null;
  /** The line alignment a text that names none takes. */
  align?: TextAlignmentValue | null;
  /** The size an icon that names none takes, in dp: any finite number above zero. */
  iconSize?: number | null;
  /** The colour of the caret of an entry inside (C# `ContentStyle.Caret`, #3010). */
  caret?: ContentStyleValue['caret'];

  constructor(config?: ContentStyleValue) {
    if (config) initialize(this, config);
  }

  /** The C# `IconSize` init accessor's refusal. */
  $settle(): void {
    if (this.iconSize != null) requireIconSize(this.iconSize, 'IconSize');
  }

  /**
   * `over`'s members laid over `under`'s (the C# `ContentStyle.Merge`): what `over` names wins, what it
   * leaves null is `under`'s. Null when both are. A style rides the role it was written for, so an
   * inner box that names a role without a style does not inherit one cut for the outer box's role.
   */
  static merge(
    under: ContentStyle | null | undefined,
    over: ContentStyle | null | undefined,
  ): ContentStyle | null;
  static merge(
    under: ContentStyleValue | null | undefined,
    over: ContentStyleValue | null | undefined,
  ): ContentStyleValue | null;
  static merge(
    under: ContentStyleValue | null | undefined,
    over: ContentStyleValue | null | undefined,
  ): ContentStyleValue | null {
    if (under == null) return over ?? null;
    if (over == null) return under;
    return new ContentStyle({
      role: over.role ?? under.role,
      type: over.type ?? (over.role == null ? under.type : null),
      maxLines: over.maxLines ?? under.maxLines,
      align: over.align ?? under.align,
      iconSize: over.iconSize ?? under.iconSize,
      caret: over.caret ?? under.caret,
    });
  }
}

/** The twin of a record: it hashes by its members, as `equals` compares it (`ValueTwinHashTests`). */
hashesByValue(ContentStyle);
