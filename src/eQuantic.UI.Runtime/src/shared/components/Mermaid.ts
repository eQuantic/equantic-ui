import { Border, Box, BoxStyle, BuildContext, ColorToken, CornerRadii, Directionality, EdgeInsets, IconGlyph, Positioned, ScrollView, SizeValue, Space, Stack, StatelessComponent, Text, Vector, VisualNodeExtensions } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { MermaidArrowhead } from "./MermaidArrowhead";
import { MermaidLayout$labelChipWidth } from "./MermaidLayout$labelChipWidth";
import { MermaidLayout$solve } from "./MermaidLayout$solve";
import { MermaidParser } from "./MermaidParser";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { listWalk as $eq$collections$listWalk } from "../../utils/list-version";

export class Mermaid extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Mermaid';
    static headSize: number = 9;
    static edgeWidth: number = 2;
    declare source: string;

    constructor(source?: any, props?: any) {
        super();
        this.source = source;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let graph = MermaidParser.parse(this.source);
        if (graph == null) return new CodeBlock(this.source, 'mermaid', { showLineNumbers: false });
        let scene = MermaidLayout$solve(graph);
        let canvas = new Stack('topStart', { width: scene.width, height: scene.height });
        let ink = theme.borderStrong;
        for (const curve of $eq$collections$listWalk(scene.curves)) canvas.add(new Positioned(new Vector(new IconGlyph('edge', curve.path, 'stroke', curve.viewBox, Mermaid.edgeWidth), curve.w, ink, null, curve.h), curve.y, null, null, curve.x));
        for (const segment of $eq$collections$listWalk(scene.segments)) canvas.add(new Positioned(new Box(new BoxStyle({ width: segment.w, height: segment.h, background: ink })), segment.y, null, null, segment.x));
        for (const arrow of $eq$collections$listWalk(scene.arrows)) canvas.add(Mermaid.placeArrowhead(arrow, ink));
        for (const label of $eq$collections$listWalk(scene.labels)) {
            let width = MermaidLayout$labelChipWidth(label.text);
            canvas.add(new Positioned(new Box(new BoxStyle({ padding: new EdgeInsets(6, 1, 6, 1), background: theme.background, border: new Border(1, theme.border), cornerRadius: new CornerRadii(6) }), new Text(label.text, 'caption', theme.textMuted, 1)), Math.fround(label.y - 10), null, null, Math.fround(label.x - Math.fround(width / 2))));
        }
        for (const placed of $eq$collections$listWalk(scene.nodes)) canvas.add(new Positioned(Mermaid.nodeView(placed, theme), placed.y, null, null, placed.x));
        return new Directionality('leftToRight', new ScrollView(canvas, 'horizontal', { width: SizeValue.fill }));
    }

    static nodeView(placed: MermaidPlacedNode, theme: any) {
        let node = placed.node;
        if (node.shape === 'diamond') return Mermaid.diamondView(placed, theme);
        let radius = (() => { const $s = node.shape; if ($s === 'circle') return Math.fround(placed.h / 2); if ($s === 'rounded') return Math.fround(placed.h / 2); return 6; })();
        return new Box(new BoxStyle({ width: placed.w, height: placed.h, background: theme.surface, border: new Border(1, theme.borderStrong), cornerRadius: new CornerRadii(radius), padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(0)) }), VisualNodeExtensions.centered(new Text(node.label, 'label', theme.textPrimary, 2, 'center')));
    }

    static diamondView(placed: MermaidPlacedNode, theme: any) {
        let side = placed.w;
        let rhombus = new IconGlyph('mermaidDiamond', 'M50 0 L100 50 L50 100 L0 50 Z', 'fill', '0 0 100 100');
        let stack = new Stack('topStart', { width: side, height: side });
        stack.add(new Vector(rhombus, side, theme.borderStrong));
        stack.add(new Positioned(new Vector(rhombus, Math.fround(side - 6), theme.surface), 3, null, null, 3));
        stack.add(new Box(new BoxStyle({ width: side, height: side }), VisualNodeExtensions.centered(new Text(placed.node.label, 'labelSmall', theme.textPrimary, 2, 'center'))));
        return stack;
    }

    static headGlyph(direction: number) {
        if (direction === 1) return new IconGlyph('mermaidHeadRight', 'M0 0 V100 L100 50 Z', 'fill', '0 0 100 100');
        if (direction === 2) return new IconGlyph('mermaidHeadUp', 'M50 0 L100 100 H0 Z', 'fill', '0 0 100 100');
        if (direction === 3) return new IconGlyph('mermaidHeadLeft', 'M100 0 V100 L0 50 Z', 'fill', '0 0 100 100');
        return new IconGlyph('mermaidHeadDown', 'M0 0 H100 L50 100 Z', 'fill', '0 0 100 100');
    }

    static placeArrowhead(arrow: MermaidArrowhead, ink: ColorToken) {
        let half = Math.fround(Math.fround(Mermaid.headSize - 1) / 2);
        let top = Math.fround(arrow.y - Mermaid.headSize);
        let start = Math.fround(arrow.x - half);
        if (arrow.direction === 1) {
            top = Math.fround(arrow.y - half);
            start = Math.fround(arrow.x - Mermaid.headSize);
        } else if (arrow.direction === 2) {
            top = arrow.y;
            start = Math.fround(arrow.x - half);
        } else if (arrow.direction === 3) {
            top = Math.fround(arrow.y - half);
            start = arrow.x;
        }
        return new Positioned(new Vector(Mermaid.headGlyph(arrow.direction), Mermaid.headSize, ink), top, null, null, start);
    }
}

