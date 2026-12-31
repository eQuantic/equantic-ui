import { $CrossAlignValue, $MainAlignValue, Brush, CornerRadii, EdgeInsets, Row, SizeValue, Space, VisualNode } from "../runtime-exports";

export function UI$row(gap: Space = new Space(), main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'center', wrap: boolean = false, runGap: Space | null = null, padding: EdgeInsets | null = null, width?: SizeValue, height?: SizeValue, background: Brush | null = null, cornerRadius?: CornerRadii, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Row(gap, main, cross, wrap, runGap, padding, width, height, background, cornerRadius, { key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

