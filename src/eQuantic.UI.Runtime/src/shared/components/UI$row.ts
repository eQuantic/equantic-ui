import { $CrossAlignValue, $MainAlignValue, EdgeInsets, Row, SizeValue, VisualNode } from "../runtime-exports";

export function UI$row(gap: number = 0, main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'center', wrap: boolean = false, runGap: number | null = null, padding: EdgeInsets | null = null, width?: SizeValue, height?: SizeValue, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Row(gap, main, cross, wrap, runGap, padding, { width: width, height: height, key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

