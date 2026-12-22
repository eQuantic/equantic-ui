import { $CrossAlignValue, $MainAlignValue, Column, EdgeInsets, SizeValue, Space, VisualNode } from "../runtime-exports";

export function UI$column(gap: Space = new Space(), main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'stretch', wrap: boolean = false, runGap: Space | null = null, padding: EdgeInsets | null = null, width?: SizeValue, height?: SizeValue, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Column(gap, main, cross, wrap, runGap, padding, { width: width, height: height, key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

