/**
 * WHERE A NUMBER CROSSES AS ITSELF, THE TWIN MAKES IT THE DISTANCE C# MADE (#2448).
 *
 * `Space`'s conversion from a number is `[ConversionPassesThrough]`, as `SizeValue`'s and `TileLength`'s are
 * (`size-seams.spec.ts`): eqc hands a twin the number, `Gap = 12` as `{ gap: 12 }`, and C# made a literal of 12 dp of it. A
 * twin that keeps the number answers `gap.step` with nothing, and is written `12px` where its server wrote the same by the
 * other road.
 *
 * `SizeSeamsTests` (eQuantic.UI.Web.Tests) derives every member a number reaches this way and holds each to a line of this
 * table, `Type(parameter)` or `Type.Property`, which builds the twin as eqc emits it, the number as the argument or in the
 * initializer's config, and answers what the twin keeps.
 */
import { describe, expect, it } from 'vitest';
import { withPatch } from '../eq';
import { Sortable } from './sortable-nodes';
import {
  BadgeTheme,
  CalendarTheme,
  ChipTheme,
  InputTheme,
  ListTheme,
  MarkdownTheme,
  MenuTheme,
  ModalTheme,
  NavigationTheme,
  NoticeTheme,
  SegmentedTheme,
  SelectionControlsTheme,
  SpaceLadder,
  TableTheme,
} from './theme-slots';
import { EdgeInsets, Space } from './value-types';
import { Anchored, Box, Column, Grid, GridTrack, Pinned, Positioned, Row, Spacer } from './vocabulary';

const box = (): Box => new Box();
const columns = (): GridTrack[] => [GridTrack.flex()];
/** `insets with { Top = 12 }` as eqc writes it: the number goes in the patch. */
const changed = (patch: object): EdgeInsets => withPatch(new EdgeInsets(), patch as Partial<EdgeInsets>);
const sorted = (indent: number): Sortable =>
  new Sortable(box(), 'list', () => {}, null, null, '', 'vertical', false, null, null, true, '', indent);

const seams: Record<string, (dp: number) => unknown> = {
  'Anchored(gap)': (dp) => new Anchored(box(), box(), 'bottomStart', null, dp).gap,
  'BadgeTheme.ActionSpacing': (dp) => new BadgeTheme({ actionSpacing: dp }).actionSpacing,
  'BadgeTheme.ActionsGap': (dp) => new BadgeTheme({ actionsGap: dp }).actionsGap,
  'BadgeTheme.BodyGap': (dp) => new BadgeTheme({ bodyGap: dp }).bodyGap,
  'BadgeTheme.CountPaddingX': (dp) => new BadgeTheme({ countPaddingX: dp }).countPaddingX,
  'BadgeTheme.EmptyPaddingX': (dp) => new BadgeTheme({ emptyPaddingX: dp }).emptyPaddingX,
  'BadgeTheme.EmptyPaddingY': (dp) => new BadgeTheme({ emptyPaddingY: dp }).emptyPaddingY,
  'BadgeTheme.WellGap': (dp) => new BadgeTheme({ wellGap: dp }).wellGap,
  'CalendarTheme.Gap': (dp) => new CalendarTheme({ gap: dp }).gap,
  'CalendarTheme.HeaderGap': (dp) => new CalendarTheme({ headerGap: dp }).headerGap,
  'CalendarTheme.PanelPadding': (dp) => new CalendarTheme({ panelPadding: dp }).panelPadding,
  'ChipTheme.Gap': (dp) => new ChipTheme({ gap: dp }).gap,
  'ChipTheme.PaddingX': (dp) => new ChipTheme({ paddingX: dp }).paddingX,
  'Column(gap)': (dp) => new Column(dp).gap,
  'Column(runGap)': (dp) => new Column(0, 'start', 'stretch', true, dp).runGap,
  'EdgeInsets(Bottom)': (dp) => new EdgeInsets(0, 0, 0, dp).bottom,
  'EdgeInsets(End)': (dp) => new EdgeInsets(0, 0, dp, 0).end,
  'EdgeInsets(Start)': (dp) => new EdgeInsets(dp, 0, 0, 0).start,
  'EdgeInsets(Top)': (dp) => new EdgeInsets(0, dp, 0, 0).top,
  'EdgeInsets.Bottom': (dp) => changed({ bottom: dp }).bottom,
  'EdgeInsets.End': (dp) => changed({ end: dp }).end,
  'EdgeInsets.Start': (dp) => changed({ start: dp }).start,
  'EdgeInsets.Top': (dp) => changed({ top: dp }).top,
  'FlexNode.Gap': (dp) => new Row(0, 'start', 'center', false, null, null, { gap: dp }).gap,
  'FlexNode.RunGap': (dp) => new Row(0, 'start', 'center', true, null, null, { runGap: dp }).runGap,
  'Grid(gap)': (dp) => new Grid(columns(), dp).gap,
  'Grid(rowGap)': (dp) => new Grid(columns(), 0, dp).rowGap,
  'Grid.Gap': (dp) => new Grid(columns(), 0, null, { gap: dp }).gap,
  'Grid.RowGap': (dp) => new Grid(columns(), 0, null, { rowGap: dp }).rowGap,
  'InputTheme.CaptionGap': (dp) => new InputTheme({ captionGap: dp }).captionGap,
  'InputTheme.Gap': (dp) => new InputTheme({ gap: dp }).gap,
  'InputTheme.LabelGap': (dp) => new InputTheme({ labelGap: dp }).labelGap,
  'InputTheme.PaddingX': (dp) => new InputTheme({ paddingX: dp }).paddingX,
  'InputTheme.PickerGap': (dp) => new InputTheme({ pickerGap: dp }).pickerGap,
  'InputTheme.PickerPaddingX': (dp) => new InputTheme({ pickerPaddingX: dp }).pickerPaddingX,
  'ListTheme.DividerInset': (dp) => new ListTheme({ dividerInset: dp }).dividerInset,
  'ListTheme.HeaderGap': (dp) => new ListTheme({ headerGap: dp }).headerGap,
  'ListTheme.ItemGap': (dp) => new ListTheme({ itemGap: dp }).itemGap,
  'ListTheme.ItemPaddingX': (dp) => new ListTheme({ itemPaddingX: dp }).itemPaddingX,
  'ListTheme.ItemPaddingY': (dp) => new ListTheme({ itemPaddingY: dp }).itemPaddingY,
  'ListTheme.SectionPaddingBottom': (dp) => new ListTheme({ sectionPaddingBottom: dp }).sectionPaddingBottom,
  'ListTheme.SectionPaddingX': (dp) => new ListTheme({ sectionPaddingX: dp }).sectionPaddingX,
  'ListTheme.SwipeActionGap': (dp) => new ListTheme({ swipeActionGap: dp }).swipeActionGap,
  'ListTheme.TextGap': (dp) => new ListTheme({ textGap: dp }).textGap,
  'ListTheme.TreeGap': (dp) => new ListTheme({ treeGap: dp }).treeGap,
  'ListTheme.TreeIndent': (dp) => new ListTheme({ treeIndent: dp }).treeIndent,
  'ListTheme.TreePaddingX': (dp) => new ListTheme({ treePaddingX: dp }).treePaddingX,
  'MarkdownTheme.BlockGap': (dp) => new MarkdownTheme({ blockGap: dp }).blockGap,
  'MarkdownTheme.HeadingSpace': (dp) => new MarkdownTheme({ headingSpace: dp }).headingSpace,
  'MarkdownTheme.ListGap': (dp) => new MarkdownTheme({ listGap: dp }).listGap,
  'MarkdownTheme.ListIndent': (dp) => new MarkdownTheme({ listIndent: dp }).listIndent,
  'MarkdownTheme.MarkerGap': (dp) => new MarkdownTheme({ markerGap: dp }).markerGap,
  'MarkdownTheme.QuoteIndent': (dp) => new MarkdownTheme({ quoteIndent: dp }).quoteIndent,
  'MarkdownTheme.QuotePaddingY': (dp) => new MarkdownTheme({ quotePaddingY: dp }).quotePaddingY,
  'MarkdownTheme.SubheadingSpace': (dp) => new MarkdownTheme({ subheadingSpace: dp }).subheadingSpace,
  'MarkdownTheme.TableCellPaddingX': (dp) => new MarkdownTheme({ tableCellPaddingX: dp }).tableCellPaddingX,
  'MarkdownTheme.TableCellPaddingY': (dp) => new MarkdownTheme({ tableCellPaddingY: dp }).tableCellPaddingY,
  'MarkdownTheme.TableHeaderPaddingY': (dp) => new MarkdownTheme({ tableHeaderPaddingY: dp }).tableHeaderPaddingY,
  'MenuTheme.ItemGap': (dp) => new MenuTheme({ itemGap: dp }).itemGap,
  'ModalTheme.BottomSheetGap': (dp) => new ModalTheme({ bottomSheetGap: dp }).bottomSheetGap,
  'ModalTheme.DialogActionGap': (dp) => new ModalTheme({ dialogActionGap: dp }).dialogActionGap,
  'ModalTheme.DialogGap': (dp) => new ModalTheme({ dialogGap: dp }).dialogGap,
  'ModalTheme.DialogGutter': (dp) => new ModalTheme({ dialogGutter: dp }).dialogGutter,
  'ModalTheme.DialogTextGap': (dp) => new ModalTheme({ dialogTextGap: dp }).dialogTextGap,
  'NavigationTheme.AppBarPaddingX': (dp) => new NavigationTheme({ appBarPaddingX: dp }).appBarPaddingX,
  'NavigationTheme.CrumbGap': (dp) => new NavigationTheme({ crumbGap: dp }).crumbGap,
  'NavigationTheme.DotGap': (dp) => new NavigationTheme({ dotGap: dp }).dotGap,
  'NavigationTheme.IndicatorInset': (dp) => new NavigationTheme({ indicatorInset: dp }).indicatorInset,
  'NavigationTheme.PageGap': (dp) => new NavigationTheme({ pageGap: dp }).pageGap,
  'NavigationTheme.PaginationGap': (dp) => new NavigationTheme({ paginationGap: dp }).paginationGap,
  'NavigationTheme.PillLabelGap': (dp) => new NavigationTheme({ pillLabelGap: dp }).pillLabelGap,
  'NavigationTheme.RailGap': (dp) => new NavigationTheme({ railGap: dp }).railGap,
  'NavigationTheme.RailPaddingY': (dp) => new NavigationTheme({ railPaddingY: dp }).railPaddingY,
  'NavigationTheme.TitleGap': (dp) => new NavigationTheme({ titleGap: dp }).titleGap,
  'NavigationTheme.TitleInset': (dp) => new NavigationTheme({ titleInset: dp }).titleInset,
  'NoticeTheme.BannerGap': (dp) => new NoticeTheme({ bannerGap: dp }).bannerGap,
  'NoticeTheme.BannerIconGap': (dp) => new NoticeTheme({ bannerIconGap: dp }).bannerIconGap,
  'NoticeTheme.ToastGap': (dp) => new NoticeTheme({ toastGap: dp }).toastGap,
  'Pinned(offset)': (dp) => new Pinned(box(), dp).offset,
  'Pinned.Offset': (dp) => new Pinned(box(), 0, { offset: dp }).offset,
  'Positioned(bottom)': (dp) => new Positioned(box(), null, null, dp).bottom,
  'Positioned(end)': (dp) => new Positioned(box(), null, dp).end,
  'Positioned(start)': (dp) => new Positioned(box(), null, null, null, dp).start,
  'Positioned(top)': (dp) => new Positioned(box(), dp).top,
  'Positioned.Bottom': (dp) => new Positioned(box(), null, null, null, null, { bottom: dp }).bottom,
  'Positioned.End': (dp) => new Positioned(box(), null, null, null, null, { end: dp }).end,
  'Positioned.Start': (dp) => new Positioned(box(), null, null, null, null, { start: dp }).start,
  'Positioned.Top': (dp) => new Positioned(box(), null, null, null, null, { top: dp }).top,
  'Row(gap)': (dp) => new Row(dp).gap,
  'Row(runGap)': (dp) => new Row(0, 'start', 'center', true, dp).runGap,
  'SegmentedTheme.Inset': (dp) => new SegmentedTheme({ inset: dp }).inset,
  'SelectionControlsTheme.LabelGap': (dp) => new SelectionControlsTheme({ labelGap: dp }).labelGap,
  'SelectionControlsTheme.SwitchInset': (dp) => new SelectionControlsTheme({ switchInset: dp }).switchInset,
  'Sortable(indent)': (dp) => sorted(dp).indent,
  'SpaceLadder.Large': (dp) => new SpaceLadder({ large: dp }).large,
  'SpaceLadder.Medium': (dp) => new SpaceLadder({ medium: dp }).medium,
  'SpaceLadder.Small': (dp) => new SpaceLadder({ small: dp }).small,
  'SpaceLadder.XLarge': (dp) => new SpaceLadder({ xLarge: dp }).xLarge,
  'SpaceLadder.XSmall': (dp) => new SpaceLadder({ xSmall: dp }).xSmall,
  'Spacer.FixedLength': (dp) => new Spacer(1, { fixedLength: dp }).fixedLength,
  'TableTheme.CellPaddingX': (dp) => new TableTheme({ cellPaddingX: dp }).cellPaddingX,
  'TableTheme.CellPaddingY': (dp) => new TableTheme({ cellPaddingY: dp }).cellPaddingY,
  'TableTheme.ColumnGap': (dp) => new TableTheme({ columnGap: dp }).columnGap,
  'TableTheme.HeaderIconGap': (dp) => new TableTheme({ headerIconGap: dp }).headerIconGap,
};

describe('a distance handed as a number is the literal C# made of it (#2448)', () => {
  it.each(Object.entries(seams))('%s', (_, held) => {
    expect(held(12), 'the twin holds a Space, not the number eqc handed it').toBeInstanceOf(Space);
    expect(held(12)).toEqual(new Space('none', 12));
    // Zero is a distance like another, never the absence of one.
    expect(held(0)).toEqual(new Space('none', 0));
  });
});
